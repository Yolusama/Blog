using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Blog.EFCoreMigration.Migrations
{
    /// <inheritdoc />
    public partial class UserActionMessageUninueType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "UniqueTypeMessageId",
                table: "UserActionMessage",
                type: "bigint",
                nullable: true,
                comment: "当前类型具有其他信息块的关联Id：Comment,MessageTrans");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UniqueTypeMessageId",
                table: "UserActionMessage");
        }
    }
}
