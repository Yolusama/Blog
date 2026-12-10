using System.Security.Cryptography;
using System.Text;
using Blog.Domain.ArticleDomain.Entity;
using Blog.Domain.UserDomain.Entity;
using Blog.Shared;
using Blog.Shared.Enums;
using Blog.Shared.Functional;

namespace Blog.UnitTest.DomainTests;

/// <summary>
/// 聚合根领域行为测试：只验证领域层内部的状态变迁与不变量，不依赖数据库、缓存、消息等基础设施。
/// </summary>
public class AggregateBehaviorTests
{
    #region 文章聚合

    [Fact]
    public void Article_NewInstance_CountersStartAtZero()
    {
        var article = new Article();

        Assert.Equal(0, article.ViewCount);
        Assert.Equal(0, article.LikeCount);
        Assert.Equal(0, article.DislikeCount);
        Assert.Equal(0, article.CollectCount);
        Assert.True(article.SavedWhenInit);
    }

    [Fact]
    public void Article_DraftConstructor_AssignsIdentifierAndDraftFlag()
    {
        var article = new Article(isDraft: true);

        Assert.False(string.IsNullOrWhiteSpace(article.Id));
        Assert.True(Guid.TryParse(article.Id, out _));
        Assert.True(article.IsDraft);
    }

    [Fact]
    public void Article_Like_IncrementsAndCancelsOppositeReaction()
    {
        var article = new Article();

        article.Dislike();
        article.Like();

        Assert.Equal(1, article.LikeCount);
        Assert.Equal(0, article.DislikeCount);
    }

    [Fact]
    public void Article_CancelLike_DoesNotGoBelowZero()
    {
        var article = new Article();

        article.CancelLike();
        article.Like();
        article.CancelLike();
        article.CancelLike();

        Assert.Equal(0, article.LikeCount);
    }

    [Fact]
    public void Article_CollectAndView_TrackCountersIndependently()
    {
        var article = new Article();

        article.View();
        article.Collect();
        article.CancelCollect();
        article.CancelCollect();

        Assert.Equal(1, article.ViewCount);
        Assert.Equal(0, article.CollectCount);
    }

    [Fact]
    public void Article_SendToBeAudited_LeavesDraftAndMarksAuditing()
    {
        var article = new Article(isDraft: true);

        article.SendToBeAudited();

        Assert.False(article.IsDraft);
        Assert.Equal(ArticlePublishStatus.Auditing.IntValue(), article.PublishStatus);
        Assert.NotNull(article.UploadTime);
    }

    #endregion

    #region 用户聚合

    [Fact]
    public void User_EncryptPassword_ProducesStableLowercaseSha256()
    {
        var user = new User();
        const string raw = "P@ssw0rd!";
        var expected = Convert
            .ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)))
            .ToLowerInvariant();

        user.EncryptPassword(raw);

        Assert.True(user.ComparePassword(expected));
        Assert.False(user.ComparePassword(raw));
    }

    [Fact]
    public void User_SetDefaultNickname_DerivesFromEmailLocalPart()
    {
        var user = new User { Email = "alice@example.com" };

        user.SetDefaultNickname();

        Assert.Equal("useralice", user.Nickname);
    }

    [Fact]
    public void User_SetDefaultNickname_WithoutAtSign_Throws()
    {
        var user = new User { Email = "invalid-email" };

        Assert.Throws<InvalidOperationException>(() => user.SetDefaultNickname());
    }

    [Fact]
    public void User_FollowAndUnfollow_AreSymmetric()
    {
        var user = new User();

        user.Follow();
        user.Follow();
        user.Unfollow();
        user.Unfollow();
        user.Unfollow();

        Assert.Equal(0, user.FollowingCount);
    }

    [Fact]
    public void User_SetBirthDay_TruncatesToDateOnly()
    {
        var user = new User();

        user.SetBirthDay(new DateTime(2000, 1, 2, 13, 45, 0));

        Assert.Equal(new DateOnly(2000, 1, 2), user.BirthDay);
    }

    #endregion

    #region 评论聚合

    [Fact]
    public void ArticleComment_NewComment_DefaultsToRootSentinel()
    {
        var comment = new ArticleComment("article-1");

        Assert.Equal("article-1", comment.ArticleId);
        Assert.Equal((long)Constants.EOF, comment.RootId);
        Assert.Equal(0, comment.LikeCount);
        Assert.False(string.IsNullOrWhiteSpace(comment.Id.ToString()));
    }

    [Fact]
    public void ArticleComment_SetRootId_RejectsSentinel()
    {
        var comment = new ArticleComment("article-1");

        Assert.Throws<ArgumentException>(() => comment.SetRootId(Constants.EOF));
    }

    [Fact]
    public void ArticleComment_SetRootId_AcceptsRealRoot()
    {
        var comment = new ArticleComment("article-1");

        comment.SetRootId(42);

        Assert.Equal(42L, comment.RootId);
    }

    [Fact]
    public void ArticleComment_LikeAndDislike_AreMutuallyExclusive()
    {
        var comment = new ArticleComment("article-1");

        comment.Like();
        comment.Dislike();

        Assert.Equal(0, comment.LikeCount);
        Assert.Equal(1, comment.DislikeCount);
    }

    #endregion
}

