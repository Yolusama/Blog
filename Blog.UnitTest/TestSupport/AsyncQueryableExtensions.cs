using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Query;

namespace Blog.UnitTest.TestSupport;

/// <summary>
/// 让内存集合支持 EF Core 的异步查询算子（<c>ToListAsync</c>、<c>LongCountAsync</c> 等）。
/// 用途：在不启动数据库的情况下，把仓储的只读查询替换为内存集合，从而对应用服务做纯单元测试。
/// </summary>
public static class AsyncQueryableExtensions
{
    /// <summary>
    /// 将内存集合包装为可被 EF Core 异步算子消费的 <see cref="IQueryable{T}"/>。
    /// </summary>
    public static IQueryable<T> AsAsyncQueryable<T>(this IEnumerable<T> source) =>
        new AsyncEnumerableStub<T>(source);
}

internal sealed class AsyncEnumerableStub<T> : EnumerableQuery<T>, IAsyncEnumerable<T>, IQueryable<T>
{
    public AsyncEnumerableStub(IEnumerable<T> enumerable) : base(enumerable) { }

    public AsyncEnumerableStub(Expression expression) : base(expression) { }

    IQueryProvider IQueryable.Provider => new AsyncQueryProviderStub<T>(this);

    public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default) =>
        new AsyncEnumeratorStub<T>(this.AsEnumerable().GetEnumerator());
}

internal sealed class AsyncEnumeratorStub<T>(IEnumerator<T> inner) : IAsyncEnumerator<T>
{
    public T Current => inner.Current;

    public ValueTask<bool> MoveNextAsync() => new(inner.MoveNext());

    public ValueTask DisposeAsync()
    {
        inner.Dispose();
        return ValueTask.CompletedTask;
    }
}

internal sealed class AsyncQueryProviderStub<T> : IAsyncQueryProvider
{
    private readonly IQueryProvider _inner;

    internal AsyncQueryProviderStub(IQueryProvider inner) => _inner = inner;

    public IQueryable CreateQuery(Expression expression) => new AsyncEnumerableStub<T>(expression);

    public IQueryable<TElement> CreateQuery<TElement>(Expression expression) =>
        new AsyncEnumerableStub<TElement>(expression);

    public object? Execute(Expression expression) => _inner.Execute(expression);

    public TResult Execute<TResult>(Expression expression) => _inner.Execute<TResult>(expression);

    public TResult ExecuteAsync<TResult>(Expression expression, CancellationToken cancellationToken = default)
    {
        // EF Core 的异步算子以 Task<T> 形式声明，这里同步执行后包装为已完成任务。
        var resultType = typeof(TResult).IsGenericType
            ? typeof(TResult).GetGenericArguments()[0]
            : typeof(TResult);

        var result = _inner.Execute(expression);

        return (TResult)typeof(Task)
            .GetMethod(nameof(Task.FromResult))!
            .MakeGenericMethod(resultType)
            .Invoke(null, [result])!;
    }
}

