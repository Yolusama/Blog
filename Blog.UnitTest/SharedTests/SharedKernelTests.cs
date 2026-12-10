using Blog.Infrastructure.Expansions;
using Blog.Shared;
using Blog.Shared.Enums;
using Blog.Shared.Functional;

namespace Blog.UnitTest.SharedTests;

/// <summary>
/// 共享内核测试：统一结果、对象拷贝、随机标识、分页与查询扩展。
/// </summary>
public class SharedKernelTests
{
    #region 统一结果模型

    [Fact]
    public void ResponseResult_Ok_CarriesMessageAndCode()
    {
        var result = ResponseResult.OK("done", 200);

        Assert.True(result.Success);
        Assert.Equal("done", result.Message);
        Assert.Equal(200, result.Code);
    }

    [Fact]
    public void ResponseResult_Fail_DefaultsToServerError()
    {
        var result = ResponseResult.Fail();

        Assert.False(result.Success);
        Assert.Equal(500, result.Code);
    }

    [Fact]
    public void ResponseResult_Generic_ExposesTypedData()
    {
        ResponseResult<int> result = ResponseResult.OK(7);

        Assert.True(result.Success);
        Assert.Equal(7, result.Data);
    }

    #endregion

    #region 对象拷贝

    private sealed class Source
    {
        public string Name { get; set; } = "source";
        public int Count { get; set; } = 3;
        public string SourceOnly { get; set; } = "ignored";
    }

    private sealed class Destination
    {
        public string Name { get; set; } = string.Empty;
        public int Count { get; set; }
        public string DestOnly { get; set; } = string.Empty;
    }

    [Fact]
    public void ShallowCopy_CopiesMatchedPropertiesOnly()
    {
        var source = new Source();

        var destination = source.ShallowCopy(new Destination());

        Assert.Equal("source", destination.Name);
        Assert.Equal(3, destination.Count);
        Assert.Equal(string.Empty, destination.DestOnly);
    }

    [Fact]
    public void ShallowCopy_CreatesTargetWhenNoneProvided()
    {
        var destination = new Source { Name = "x" }.ShallowCopy<Source, Destination>();

        Assert.Equal("x", destination.Name);
    }

    [Fact]
    public void ShallowCopy_InvokesPostCopyCallback()
    {
        var invoked = false;

        var destination = new Source().ShallowCopy(new Destination(), (_, _) => invoked = true);

        Assert.True(invoked);
        Assert.Equal("source", destination.Name);
    }

    #endregion

    #region 标识生成

    [Fact]
    public void RandomGenerator_Guid_IsParsable()
    {
        var value = RandomGenerator.Guid();

        Assert.True(Guid.TryParse(value, out _));
    }

    [Fact]
    public void RandomGenerator_SnowflakeId_IsMonotonic()
    {
        var first = RandomGenerator.SnowflakeId();
        var second = RandomGenerator.SnowflakeId();

        Assert.True(first > 0);
        Assert.True(second > first);
    }

    [Fact]
    public void RandomGenerator_GenerateNum_HonorsLengthAndAlphabet()
    {
        var code = RandomGenerator.GenerateNum(6);

        Assert.Equal(6, code.Length);
        Assert.All(code, c => Assert.True(char.IsAsciiDigit(c)));
    }

    [Fact]
    public void RandomGenerator_GenerateByAlphabet_HonorsLength()
    {
        Assert.Equal(10, RandomGenerator.GenerateByAlphabet(10).Length);
    }

    [Fact]
    public void IntValue_ConvertsEnumToUnderlyingInt()
    {
        Assert.Equal(1, ArticlePublishStatus.Published.IntValue());
    }

    #endregion

    #region 分页与查询扩展

    // 查询扩展对泛型参数有引用类型约束，故使用引用类型作为被测元素。
    private sealed class Item
    {
        public int Value { get; init; }
    }

    private static IQueryable<Item> CreateItems(int count) =>
        Enumerable.Range(1, count).Select(v => new Item { Value = v }).AsQueryable();

    [Fact]
    public void WhereIf_SkipsPredicateWhenConditionIsFalse()
    {
        var source = CreateItems(5);

        var result = source.WhereIf(false, x => x.Value > 3).ToList();

        Assert.Equal(5, result.Count);
    }

    [Fact]
    public void WhereIf_AppliesPredicateWhenConditionIsTrue()
    {
        var source = CreateItems(5);

        var result = source.WhereIf(true, x => x.Value > 3).Select(x => x.Value).ToList();

        Assert.Equal(new[] { 4, 5 }, result);
    }

    [Fact]
    public void Page_UsesOneBasedPageIndex()
    {
        var source = CreateItems(10);

        var result = source.Page(page: 2, pageSize: 3).Select(x => x.Value).ToList();

        Assert.Equal(new[] { 4, 5, 6 }, result);
    }

    [Fact]
    public void Count_ReportsTotalBeforePaging()
    {
        var source = CreateItems(10);

        var paged = source.Count(out var total).Page(2, 3);

        Assert.Equal(10, total);
        Assert.Equal(3, paged.Count());
    }

    [Fact]
    public void ToPagedResult_MapsMetadataAndMaterializesData()
    {
        IEnumerable<int> source = [1, 2, 3];

        var result = source.ToPagedResult(page: 1, pageSize: 3, total: 9);

        Assert.Equal(1, result.Page);
        Assert.Equal(3, result.PageSize);
        Assert.Equal(9, result.Total);
        Assert.Equal(3, result.Data.Count);
    }

    #endregion
}

