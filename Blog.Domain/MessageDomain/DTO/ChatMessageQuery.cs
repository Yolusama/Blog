using Blog.Shared;

namespace Blog.Domain.MessageDomain.DTO;

public class ChatMessageQuery : BasePageQuery
{
    public string HeadMessageId { get; set; }
}