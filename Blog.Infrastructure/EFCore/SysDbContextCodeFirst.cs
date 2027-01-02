using System.Reflection;
using Blog.Domain.ArticleDomain.Entity;
using Blog.Domain.CommonDomain;
using Blog.Domain.MessageDomain.Entity;
using Blog.Domain.UserDomain.Entity;
using Blog.Shared;
using Microsoft.EntityFrameworkCore;

namespace Blog.Infrastructure;

public partial class SysDbContext
{
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

        #region 用户表迁移

        builder.Entity<User>().ToTable(nameof(User), t => t.HasComment("用户表"));
        builder.Entity<User>().HasKey(u => u.Id);

        builder.Entity<User>().Property(u => u.Id)
            .UseMySqlIdentityColumn()
            .HasComment("用户Id")
            .HasColumnType("int");
        builder.Entity<User>().Property(u => u.Email)
            .HasMaxLength(100)
            .IsRequired()
            .HasComment("邮箱");
        builder.Entity<User>().HasIndex(u => u.Email).IsUnique();
        builder.Entity<User>().Property(u => u.Password)
            .IsRequired()
            .HasMaxLength(256)
            .HasComment("密码");
        builder.Entity<User>().Property(u => u.Nickname)
            .IsRequired()
            .HasMaxLength(64)
            .HasComment("昵称");
        builder.Entity<User>().Property(u => u.Avatar)
            .HasMaxLength(50)
            .HasComment("头像");
        builder.Entity<User>().Property(u => u.Gender)
            .HasDefaultValue(0)
            .HasComment("性别");
        builder.Entity<User>().Property(u => u.SimpleIntroduction)
            .IsRequired(false)
            .HasMaxLength(1000)
            .HasComment("简介");
        builder.Entity<User>().Property(u => u.BirthDay)
            .HasColumnType("date")
            .HasComment("生日");
        builder.Entity<User>().Property(u => u.Region)
            .IsRequired(false)
            .HasMaxLength(128)
            .HasComment("地区");
        builder.Entity<User>().Property(u => u.CreateTime)
            .HasColumnType("datetime")
            .HasComment("创建时间");
        builder.Entity<User>().Property(u => u.LastLoginTime)
            .HasColumnType("datetime")
            .HasComment("上次登录时间");
        builder.Entity<User>().Property(u => u.FollowingCount)
            .HasDefaultValue(0)
            .HasComment("关注数");
        builder.Entity<User>().Property(u => u.FansCount)
            .HasDefaultValue(0)
            .HasComment("粉丝数/被关在数");

        builder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique()
            .HasDatabaseName("Index_User_Email");

        #endregion

        #region 文章表迁移

        builder.Entity<Article>().ToTable(nameof(Article),
            t => t.HasComment("文章表"));
        builder.Entity<Article>()
            .HasKey(a => a.Id);

        builder.Entity<Article>()
            .Property(a => a.Id)
            .HasMaxLength(64)
            .HasComment("文章Id");
        builder.Entity<Article>()
            .Property(a => a.Title)
            .HasMaxLength(256)
            .HasComment("标题");
        builder.Entity<Article>()
            .Property(a => a.Content)
            .HasMaxLength(100)
            .IsRequired(false)
            .HasComment("文章最终内容指向源");
        builder.Entity<Article>()
            .Property(a => a.Abstract)
            .IsRequired(false)
            .HasMaxLength(256);
        builder.Entity<Article>()
            .Property(a => a.IsDraft)
            .HasComment("是否为草稿")
            .HasColumnType("tinyint(1)");
        builder.Entity<Article>()
            .Property(a => a.Abstract)
            .HasMaxLength(128)
            .IsRequired(false)
            .HasComment("摘要");
        builder.Entity<Article>()
            .Property(a => a.CreateTime)
            .HasComment("创建时间")
            .HasColumnType("datetime");
        builder.Entity<Article>()
            .Property(a => a.UpdateTime)
            .HasComment("更新时间")
            .HasColumnType("datetime");
        builder.Entity<Article>()
            .Property(a => a.UploadTime)
            .HasComment("正式上传时间")
            .HasColumnType("datetime");
        builder.Entity<Article>()
            .Property(a => a.AuthorId)
            .HasComment("作者Id")
            .HasColumnType("int");
        builder.Entity<Article>()
            .Property(x => x.ViewCount)
            .IsRequired()
            .HasComment("查看数");
        builder.Entity<Article>().Property(x => x.LikeCount)
            .HasComment("点赞数");
        builder.Entity<Article>().Property(x => x.DislikeCount)
            .IsRequired()
            .HasComment("点踩数");
        builder.Entity<Article>().Property(x => x.Cover)
            .IsRequired()
            .HasMaxLength(100)
            .HasComment("文章封面");
        builder.Entity<Article>().Property(x => x.SavedWhenInit)
            .HasColumnType("tinyint(1)")
            .HasComment("初始化保存,在手动保存后失效");
        builder.Entity<Article>().Property(x => x.PublishTime)
            .HasComment("发布时间")
            .HasColumnType("datetime");
        builder.Entity<Article>().Property(x => x.CollectCount)
            .HasComment("收藏数");
        builder.Entity<Article>().Property(x => x.PublishStatus)
            .IsRequired(false)
            .HasComment("发布状态");
        builder.Entity<Article>().Property(x => x.CreationDeclaration)
            .HasMaxLength(256)
            .HasComment("创作声明");
        builder.Entity<Article>().Property(x => x.IsDeleted)
            .HasColumnType("TINYINT(1)")
            .HasComment("删除标识");

        builder.Entity<Article>()
            .HasIndex(e => e.AuthorId)
            .HasDatabaseName("IDX_Article_AuthorId");
        builder.Entity<Article>()
            .HasIndex(e => e.CreateTime)
            .HasDatabaseName("IDX_Article_CreateTime");
        builder.Entity<Article>()
            .HasIndex(e => e.IsDraft)
            .HasDatabaseName("IDX_Article_IsDraft");
        builder.Entity<Article>()
            .HasIndex(e => e.PublishStatus)
            .HasDatabaseName("IDX_Article_PublishStatus");

        #endregion

        #region 文章选项信息表迁移

        builder.Entity<ArticleOptions>().ToTable(nameof(ArticleOptions), t =>
            t.HasComment("文章选项信息表"));

        builder.Entity<ArticleOptions>()
            .HasKey(x => x.Id);
        builder.Entity<ArticleOptions>()
            .Property(x => x.Id)
            .HasColumnType("bigint")
            .HasComment("文章选项信息Id");
        builder.Entity<ArticleOptions>()
            .Property(x => x.ArticleId)
            .IsRequired()
            .HasMaxLength(64)
            .HasComment("文章Id");
        builder.Entity<ArticleOptions>()
            .Property(x => x.UserId)
            .IsRequired()
            .HasMaxLength(64)
            .HasComment("用户Id");
        builder.Entity<ArticleOptions>()
            .Property(x => x.Liked)
            .HasColumnType("tinyint(1)")
            .HasComment("是否点赞");
        builder.Entity<ArticleOptions>()
            .Property(x => x.DisLiked)
            .HasColumnType("tinyint(1)")
            .HasComment("是否点踩");
        builder.Entity<ArticleOptions>()
            .Property(x => x.Viewed)
            .HasColumnType("tinyint(1)")
            .HasComment("是否查看过");
        builder.Entity<ArticleOptions>()
            .Property(x => x.HasCommentedOn)
            .HasColumnType("tinyint(1)")
            .HasComment("是否已评论过该文章");
        builder.Entity<ArticleOptions>()
            .Property(x => x.HasCollected)
            .HasColumnType("tinyint(1)")
            .HasComment("是否已收藏该文章");
        builder.Entity<ArticleOptions>()
            .Property(x => x.CreateTime)
            .HasComment("创建时间");
        builder.Entity<ArticleOptions>()
            .Property(x => x.UpdateTime)
            .HasComment("更新时间");

        builder.Entity<ArticleOptions>()
            .HasIndex(x => x.CreateTime)
            .HasDatabaseName("Index_ArticleOptions_CreateTime");
        builder.Entity<ArticleOptions>()
            .HasIndex(x => new { x.ArticleId, x.UserId })
            .HasDatabaseName("Index_ArticleOptions_ArticleId_UserId");

        #endregion

        #region 文字评论表迁移

        builder.Entity<ArticleComment>()
            .ToTable(nameof(ArticleComment), t => t.HasComment("文章评论表"));
        builder.Entity<ArticleComment>()
            .HasKey(x => x.Id);
        builder.Entity<ArticleComment>()
            .Property(x => x.Id)
            .HasColumnType("bigint")
            .HasComment("文章评论Id");
        builder.Entity<ArticleComment>().Property(x => x.Content)
            .IsRequired()
            .HasMaxLength(2000)
            .HasComment("内容");
        builder.Entity<ArticleComment>()
            .Property(x => x.CreateTime)
            .HasComment("创建时间");
        builder.Entity<ArticleComment>().Property(x => x.LikeCount)
            .IsRequired()
            .HasComment("喜欢数");
        builder.Entity<ArticleComment>()
            .Property(x => x.DislikeCount)
            .IsRequired()
            .HasComment("讨厌数");
        builder.Entity<ArticleComment>()
            .Property(x => x.ArticleId)
            .IsRequired()
            .HasMaxLength(64)
            .HasComment("文章Id");
        builder.Entity<ArticleComment>().Property(x => x.RootId)
            .IsRequired()
            .HasDefaultValue(Constants.EOF)
            .HasComment("根ID（指向根评论的 Id，根评论为 -1），防止嵌套过深往往只有一个根评论");
        builder.Entity<ArticleComment>().Property(x => x.UserId)
            .IsRequired()
            .HasComment("发起者");
        builder.Entity<ArticleComment>().Property(x => x.CommentToId)
            .IsRequired(false)
            .HasColumnType("bigint")
            .HasComment("除根评论外的评论Id，根评论此项为空");
        builder.Entity<ArticleComment>().Property(x => x.PostTime)
            .IsRequired(false)
            .HasComment("发表时间");

        builder.Entity<ArticleComment>()
            .HasIndex(x => x.RootId)
            .HasDatabaseName("IX_ArticleComment_RootId");
        builder.Entity<ArticleComment>()
            .HasIndex(x => x.ArticleId)
            .HasDatabaseName("IX_ArticleComment_Article");
        builder.Entity<ArticleComment>()
            .HasIndex(x => x.PostTime)
            .HasDatabaseName("IX_ArticleComment_PostTime");

        #endregion

        #region 文章资源表迁移

        builder.Entity<ArticleSource>().ToTable(nameof(ArticleSource),
            t => t.HasComment("文章内资源表"));
        builder.Entity<ArticleSource>()
            .HasKey(x => x.Id);

        builder.Entity<ArticleSource>()
            .Property(x => x.Id)
            .UseMySqlIdentityColumn()
            .HasColumnType("bigint");
        builder.Entity<ArticleSource>().Property(x => x.FileName)
            .HasMaxLength(255)
            .IsRequired(false) // string? -> 可空
            .HasComment("文件名");
        builder.Entity<ArticleSource>().Property(x => x.ArticleId)
            .IsRequired()
            .HasMaxLength(64) // 与 Article 主键长度一致
            .HasComment("文章Id");
        builder.Entity<ArticleSource>().Property(x => x.Url)
            .HasMaxLength(2000) // 按需调整；超长可去掉这行用 nvarchar(max)
            .HasComment("源地址/其他资源链接");
        builder.Entity<ArticleSource>().Property(x => x.IsHyperLink)
            .HasDefaultValue(false)
            .IsRequired()
            .HasComment("是否是超链接");
        builder.Entity<ArticleSource>()
            .Property(x => x.CreateTime) // SQL Server；MySQL 用 CURRENT_TIMESTAMP
            .HasComment("创建时间");
        builder.Entity<ArticleSource>().HasIndex(x => x.ArticleId)
            .HasDatabaseName("IX_ArticleSource_ArticleId");
        builder.Entity<ArticleSource>()
            .HasIndex(x => x.CreateTime)
            .HasDatabaseName("IX_ArticleSourceCreateTime");

        #endregion

        #region 文章评论选项信息表迁移

        builder.Entity<ArticleCommentOptions>()
            .ToTable(nameof(ArticleCommentOptions), t => t.HasComment("文章评论选项信息表"));

        builder.Entity<ArticleCommentOptions>(configure =>
        {
            configure.HasKey(x => x.Id);

            configure.Property(x => x.Id)
                .HasColumnType("bigint")
                .UseMySqlIdentityColumn()
                .HasComment("文章评论选项信息Id");
            configure.Property(x => x.CommentId)
                .IsRequired()
                .HasColumnType("bigint")
                .HasComment("文章评论Id");
            configure.Property(x => x.UserId)
                .IsRequired()
                .HasColumnType("int")
                .HasComment("用户Id");
            configure.Property(x => x.Liked)
                .IsRequired()
                .HasColumnType("tinyint(1)")
                .HasComment("是否点赞");
            configure.Property(x => x.Disliked)
                .IsRequired()
                .HasColumnType("tinyint(1)")
                .HasComment("是否点踩");
            configure.Property(x => x.CreateTime)
                .HasColumnType("datetime")
                .HasComment("创建时间");
            configure.Property(x => x.UpdateTime)
                .HasColumnType("datetime")
                .HasComment("修改时间");

            configure.HasIndex(x => x.UserId)
                .HasDatabaseName("IX_ArticleCommentOptions_UserId");
            configure.HasIndex(x => x.CommentId)
                .HasDatabaseName("IX_ArticleCommentOptions_CommentId");
            configure.HasIndex(x => x.CreateTime)
                .HasDatabaseName("Index_ArticleCommentOptions_CreateTime");
        });

        #endregion

        #region API审计日志表迁移

        builder.Entity<ProjectAuditLog>()
            .ToTable(nameof(ProjectAuditLog), t => t.HasComment("API审计日志表"));

        builder.Entity<ProjectAuditLog>(configure =>
        {
            configure.HasKey(x => x.Id);

            configure.Property(x => x.Id)
                .UseMySqlIdentityColumn()
                .HasColumnType("bigint")
                .HasComment("日志Id");
            configure.Property(x => x.ActionName)
                .HasMaxLength(128)
                .IsRequired()
                .HasComment("Action方法名");
            configure.Property(x => x.ServiceName)
                .HasMaxLength(128)
                .IsRequired()
                .HasComment("服务/控制器名");
            configure.Property(x => x.ActionType)
                .HasMaxLength(16)
                .IsRequired()
                .HasComment("请求方式");
            configure.Property(x => x.ActionDesc)
                .HasMaxLength(200)
                .IsRequired()
                .HasComment("Action描述内容");
            configure.Property(x => x.Route)
                .HasMaxLength(200)
                .IsRequired()
                .HasComment("请求路由");
            configure.Property(x => x.RemoteIpAddr)
                .HasMaxLength(64)
                .IsRequired(false)
                .HasComment("远程请求IP");
            configure.Property(x => x.ParameterJson)
                .HasColumnType("json")
                .IsRequired(false)
                .HasComment("请求参数Json");
            configure.Property(x => x.Exception)
                .HasColumnType("longtext")
                .IsRequired(false)
                .HasComment("异常信息");
            configure.Property(x => x.ExecutionTime)
                .HasColumnType("datetime")
                .HasComment("执行时间");
            configure.Property(x => x.ExecutionDuration)
                .HasComment("执行耗时（毫秒）");
            configure.Property(x => x.ClientInfo)
                .HasMaxLength(200)
                .HasComment("客户端请求信息（请求头User-Agent)");

            configure.HasIndex(x => x.ExecutionTime)
                .HasDatabaseName("IX_ProjectAuditLog_ExecutionTime");
            configure.HasIndex(x => x.ActionName)
                .HasDatabaseName("IX_ProjectAuditLog_ActionName");
        });

        #endregion

        #region 用户选项信息表

        builder.Entity<UserOptions>(configurer =>
        {
            configurer.ToTable(nameof(UserOptions), t => t.HasComment("用户选项信息表"));
            configurer.HasKey(uo => uo.Id);

            configurer.Property(uo => uo.Id)
                .HasMaxLength(64)
                .HasComment("用户选项信息表Id");
            configurer.Property(uo => uo.UserId)
                .HasMaxLength(64)
                .HasComment("用户Id");
            configurer.Property(uo => uo.ObjectId)
                .HasMaxLength(64)
                .HasComment("用户操作对象的用户Id");
            configurer.Property(uo => uo.IsFollowing)
                .HasColumnType("TINYINT(1)")
                .HasComment("是否已关注");

            configurer.HasIndex(uo => uo.UserId)
                .HasDatabaseName("IX_UserOptions_UserId");
            configurer.HasIndex(uo => uo.ObjectId)
                .HasDatabaseName("IX_UserOptions_ObjectId");
        });

        #endregion

        #region 通知信息表迁移

        builder.Entity<Notification>(configurer =>
        {
            configurer.ToTable(nameof(Notification), t => t.HasComment("通知信息表"));

            configurer.HasKey(n => n.Id);

            configurer.Property(n => n.Content)
                .HasMaxLength(200)
                .IsRequired()
                .HasComment("消息内容");
            configurer.Property(n => n.CreateTime)
                .IsRequired(false)
                .HasColumnType("datetime")
                .HasComment("创建时间");
            configurer.Property(n => n.Type)
                .HasColumnType("int")
                .HasComment("通知消息类性：1.评论回复@，2.收到点赞/点踩，3.用户消息传输，4.文章被收藏");
            configurer.Property(n => n.IsRead)
                .HasColumnType("tinyint(1)")
                .HasComment("是否已读");
            configurer.Property(n => n.SenderId)
                .HasComment("发送方Id");
            configurer.Property(n => n.ReceiverId)
                .HasComment("接收方Id");
            configurer.Property(n => n.SourceId)
                .HasComment("消息源Id");

            configurer.HasIndex(n => n.SenderId).HasDatabaseName("Index_Notification_SenderId");
            configurer.HasIndex(n => n.ReceiverId).HasDatabaseName("Index_Notification_ReceiverId");
            configurer.HasIndex(n => n.Type).HasDatabaseName("Index_Notification_Type");
        });

        #endregion

        #region MQ Action执行审计日志表迁移

        builder.Entity<MQActionAuditLog>(configurer =>
        {
            configurer.ToTable(nameof(MQActionAuditLog), t => t.HasComment("MQAction审计日志"));

            configurer.HasKey(ml => ml.Id);

            configurer.Property(ml => ml.Id)
                .HasColumnType("bigint")
                .HasComment("MQ执行日志Id")
                .UseMySqlIdentityColumn();
            configurer.Property(ml => ml.Action)
                .HasMaxLength(50)
                .HasComment("MQ执行的Action");
            configurer.Property(ml => ml.QueueName)
                .HasMaxLength(50)
                .HasComment("队列名");
            configurer.Property(ml => ml.Exchange)
                .HasMaxLength(50)
                .HasComment("交换机");
            configurer.Property(ml => ml.ParametersJson)
                .HasColumnType("json")
                .HasComment("参数Json");
            configurer.Property(ml => ml.Exception)
                .HasColumnType("longtext")
                .HasComment("执行最终产生的异常");
            configurer.Property(ml => ml.ProduceTime)
                .HasColumnType("datetime")
                .HasComment("消息生产发布时间");
            configurer.Property(ml => ml.ConsumeTime)
                .HasColumnType("datetime")
                .HasComment("消息最终消费的时间");
            configurer.Property(ml => ml.RetryCount)
                .HasColumnType("int")
                .HasComment("手工重试的次数");
            configurer.Property(ml => ml.FinalExecuteTime)
                .HasComment("最终执行耗时：ms");
            configurer.Property(ml => ml.RemoteIPAddr)
                .HasMaxLength(100)
                .HasComment("远程IP地址");
            configurer.Property(ml => ml.ActionDesc)
                .HasMaxLength(100)
                .HasComment("执行的Action描述信息");
            configurer.Property(ml => ml.Route)
                .HasMaxLength(100)
                .HasComment("消息队列的RouteKey");

            configurer.HasIndex(ml => ml.Action).HasDatabaseName("Index_MQAction_Action");
            configurer.HasIndex(ml => new { ml.Exchange, ml.QueueName })
                .HasDatabaseName("Index_MQAction_Exchange_QueueName");
        });

        #endregion

        #region 用户行为消息表迁移

        builder.Entity<UserActionMessage>(configurer =>
        {
            configurer.ToTable(nameof(UserActionMessage), t => t.HasComment("用户行为消息"));

            configurer.HasKey(m => m.Id);

            configurer.Property(m => m.Id)
                .HasColumnType("bigint")
                .HasComment("消息Id");
            configurer.Property(m => m.CreateTime)
                .HasColumnType("datetime")
                .HasComment("消息传递时间");
            configurer.Property(m => m.NotificationDetailType)
                .HasColumnType("int")
                .HasComment("消息通知详细类型");
            configurer.Property(m => m.Content)
                .HasMaxLength(200)
                .HasComment("内容");
            configurer.Property(m => m.SenderId)
                .HasComment("发送者Id");
            configurer.Property(m => m.ReceiverId)
                .HasComment("接收者Id");
            configurer.Property(m => m.IsRead)
                .HasColumnType("tinyint(1)")
                .HasComment("是否已读");
            configurer.Property(m => m.ActionDesc)
                .HasMaxLength(100)
                .HasComment("通知内容描述");
            configurer.Property(m => m.UpdateTime)
                .HasColumnType("datetime")
                .HasComment("更新时间");
            configurer.Property(m => m.UniqueTypeMessageId)
                .HasColumnType("bigint")
                .IsRequired(false)
                .HasComment("当前类型具有其他信息块的关联Id：Comment,MessageTrans");
            configurer.Property(m => m.SourceId)
                .IsRequired(false)
                .HasMaxLength(64)
                .HasComment("源Id，指向源对象的Id，用于追踪消息来源");

            configurer.HasIndex(m => m.SenderId).HasDatabaseName("Index_UserActionMessage_SenderId");
            configurer.HasIndex(m => m.ReceiverId).HasDatabaseName("Index_UserActionMessage_ReceiverId");
            configurer.HasIndex(m => m.NotificationDetailType)
                .HasDatabaseName("Index_UserActionMessage_NotificationDetailType");
        });

        #endregion

        #region 评论消息表迁移

        builder.Entity<CommentMessage>(configurer =>
        {
            configurer.ToTable(nameof(CommentMessage), t => t.HasComment("评论消息表"));

            configurer.HasKey(cm => cm.Id);
            configurer.Property(cm => cm.Id)
                .HasColumnType("bigint")
                .HasComment("评论消息Id");
            configurer.Property(cm => cm.Content)
                .HasMaxLength(2000)
                .HasComment("评论内容");
            configurer.Property(cm => cm.CreateTime)
                .HasColumnType("datetime")
                .HasComment("评论时间");
            configurer.Property(cm => cm.CommentId)
                .HasColumnType("bigint")
                .HasComment("被回复的评论Id");
            configurer.Property(cm => cm.SenderId)
                .HasColumnType("bigint")
                .HasComment("发送者Id");
            configurer.Property(cm => cm.ReceiverId)
                .HasColumnType("bigint")
                .HasComment("接收者Id");
            configurer.Property(cm => cm.IsRead)
                .IsRequired()
                .HasColumnType("tinyint(1)")
                .HasComment("是否已读");
            configurer.HasIndex(cm => cm.CommentId)
                .HasDatabaseName("Index_CommentMessage_CommentId");
            configurer.HasIndex(cm => cm.SenderId)
                .HasDatabaseName("Index_CommentMessage_SenderId");
            configurer.HasIndex(cm => cm.ReceiverId)
                .HasDatabaseName("Index_CommentMessage_ReceiverId");
        });

        #endregion

        #region 头部消息表迁移

        builder.Entity<HeadMessage>(configurer =>
        {
            configurer.ToTable(nameof(HeadMessage), t => t.HasComment("头部消息"));

            configurer.HasKey(hm => hm.Id);

            configurer.Property(hm => hm.Id)
                .HasMaxLength(64)
                .HasComment("头部消息Id");
            configurer.Property(hm => hm.SenderId)
                .HasColumnType("int")
                .HasComment("发送方Id");
            configurer.Property(hm => hm.ReceiverId)
                .HasColumnType("int")
                .HasComment("接收方Id");
            configurer.Property(hm => hm.Content)
                .HasMaxLength(2000)
                .IsRequired()
                .HasComment("内容");
            configurer.Property(hm => hm.IsRead)
                .IsRequired()
                .HasColumnType("tinyint(1)")
                .HasComment("是否已读");
            configurer.Property(hm => hm.CreateTime)
                .HasColumnType("datetime")
                .HasComment("创建时间");
            configurer.Property(hm => hm.LastUpdateTime)
                .HasColumnType("datetime")
                .HasComment("更新时间");

            configurer.HasIndex(hm => hm.SenderId)
                .HasDatabaseName("Index_HeadMessage_SenderId");
            configurer.HasIndex(hm => hm.ReceiverId)
                .HasDatabaseName("Index_HeadMessage_ReceiverId");
            configurer.HasIndex(hm => hm.LastUpdateTime)
                .HasDatabaseName("Index_HeadMessage_LastUpdateTime");
        });

        #endregion

        #region 聊天消息表迁移

        builder.Entity<ChatMessage>(configurer =>
        {
            configurer.ToTable(nameof(ChatMessage), t => t.HasComment("聊天消息"));

            configurer.HasKey(cm => cm.Id);

            configurer.Property(cm => cm.Id)
                .HasColumnType("bigint")
                .HasComment("聊天消息Id");
            configurer.Property(cm => cm.SenderId)
                .HasColumnType("int")
                .HasComment("发送者Id");
            configurer.Property(cm => cm.ReceiverId)
                .HasColumnType("int")
                .HasComment("接收者Id");
            configurer.Property(cm => cm.Content)
                .HasMaxLength(2000)
                .IsRequired()
                .HasComment("消息内容");
            configurer.Property(cm => cm.IsRead)
                .IsRequired()
                .HasColumnType("tinyint(1)")
                .HasComment("是否已读");
            configurer.Property(cm => cm.CreateTime)
                .HasColumnType("datetime")
                .HasComment("创建时间");
            configurer.Property(cm => cm.Type)
                .HasColumnType("int")
                .HasComment("消息类型");
            configurer.Property(cm => cm.FileName)
                .HasMaxLength(255)
                .IsRequired(false)
                .HasComment("文件名");
            configurer.Property(cm => cm.FileSize)
                .HasColumnType("bigint")
                .IsRequired(false)
                .HasComment("文件大小");
            configurer.Property(cm => cm.IsSelf)
                .IsRequired()
                .HasColumnType("tinyint(1)")
                .HasComment("是否由自己发起");
            configurer.Property(cm => cm.HeadMessageId)
                .HasMaxLength(64)
                .IsRequired()
                .HasComment("头部消息Id");

            configurer.HasIndex(cm => cm.SenderId)
                .HasDatabaseName("Index_ChatMessage_SenderId");
            configurer.HasIndex(cm => cm.ReceiverId)
                .HasDatabaseName("Index_ChatMessage_ReceiverId");
            configurer.HasIndex(cm => cm.CreateTime)
                .HasDatabaseName("Index_ChatMessage_CreateTime");
        });

        #endregion
    }
}

