namespace Blog.Domain.UserDomain.ValueObjects;

public struct UserStatisticVO
{
    public int FansCount { get; set; }
    public int LikesCount { get; set; }
    public int FollowingCount { get; set; }
}