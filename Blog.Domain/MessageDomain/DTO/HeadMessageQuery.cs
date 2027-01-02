using Blog.Shared;

namespace Blog.Domain.MessageDomain.DTO;

public class HeadMessageQuery : BasePageQuery
{
    public int UserId { get; set; }
}