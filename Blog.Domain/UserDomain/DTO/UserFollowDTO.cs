namespace Blog.Domain.UserDomain.DTO;

public class UserFollowDTO
{
    public int UserId { get; set; }
    public int TargetUserId { get; set; }
    public bool ToCancel { get; set; }
}