using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Blog.EFCoreMigration.Migrations
{
    /// <inheritdoc />
    public partial class UserActionMessage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CommentMessage",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false, comment: "评论消息Id")
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    Content = table.Column<string>(type: "varchar(2000)", maxLength: 2000, nullable: false, comment: "评论内容")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    CreateTime = table.Column<DateTime>(type: "datetime", nullable: true, comment: "评论时间"),
                    CommentId = table.Column<long>(type: "bigint", nullable: false, comment: "被回复的评论Id"),
                    SenderId = table.Column<long>(type: "bigint", nullable: false, comment: "发送者Id"),
                    SenderName = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false, comment: "发送者名称")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    SenderAvatar = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false, comment: "发送者头像")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ReceiverId = table.Column<long>(type: "bigint", nullable: false, comment: "接收者Id"),
                    IsRead = table.Column<bool>(type: "tinyint(1)", nullable: false, comment: "是否已读")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommentMessage", x => x.Id);
                },
                comment: "评论消息表")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "UserActionMessage",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false, comment: "消息Id")
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    CreateTime = table.Column<DateTime>(type: "datetime", nullable: false, comment: "消息传递时间"),
                    NotificationDetailType = table.Column<int>(type: "int", nullable: false, comment: "消息通知详细类型"),
                    Content = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false, comment: "内容")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    SenderId = table.Column<int>(type: "int", nullable: false, comment: "发送者Id"),
                    SenderName = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false, comment: "发送者名称")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    SenderAvatar = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false, comment: "发送者头像")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ReceiverId = table.Column<int>(type: "int", nullable: false, comment: "接收者Id"),
                    IsRead = table.Column<bool>(type: "tinyint(1)", nullable: false, comment: "是否已读"),
                    ActionDesc = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false, comment: "通知内容描述")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    UpdateTime = table.Column<DateTime>(type: "datetime", nullable: false, comment: "更新时间")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserActionMessage", x => x.Id);
                },
                comment: "用户行为消息")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "Index_CommentMessage_CommentId",
                table: "CommentMessage",
                column: "CommentId");

            migrationBuilder.CreateIndex(
                name: "Index_CommentMessage_ReceiverId",
                table: "CommentMessage",
                column: "ReceiverId");

            migrationBuilder.CreateIndex(
                name: "Index_CommentMessage_SenderId",
                table: "CommentMessage",
                column: "SenderId");

            migrationBuilder.CreateIndex(
                name: "Index_UserActionMessage_NotificationDetailType",
                table: "UserActionMessage",
                column: "NotificationDetailType");

            migrationBuilder.CreateIndex(
                name: "Index_UserActionMessage_ReceiverId",
                table: "UserActionMessage",
                column: "ReceiverId");

            migrationBuilder.CreateIndex(
                name: "Index_UserActionMessage_SenderId",
                table: "UserActionMessage",
                column: "SenderId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CommentMessage");

            migrationBuilder.DropTable(
                name: "UserActionMessage");
        }
    }
}
