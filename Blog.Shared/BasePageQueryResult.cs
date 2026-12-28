namespace Blog.Shared;

public class BasePageQueryResult<T>
{
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPage => (int)Math.Ceiling(Total * 1.0d / PageSize);
    public List<T> Data { get; set; }
    public long Total { get; set; }
}