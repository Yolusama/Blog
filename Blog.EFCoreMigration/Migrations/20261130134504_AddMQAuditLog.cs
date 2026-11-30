using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Blog.EFCoreMigration.Migrations
{
    /// <inheritdoc />
    public partial class AddMQAuditLog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MQActionAuditLog",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false, comment: "MQ执行日志Id")
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    QueueName = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false, comment: "队列名")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Exchange = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false, comment: "交换机")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Action = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false, comment: "MQ执行的Action")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ParametersJson = table.Column<string>(type: "json", nullable: false, comment: "参数Json")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Exception = table.Column<string>(type: "longtext", nullable: true, comment: "执行最终产生的异常")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ProduceTime = table.Column<DateTime>(type: "datetime", nullable: true, comment: "消息生产发布时间"),
                    ConsumeTime = table.Column<DateTime>(type: "datetime", nullable: true, comment: "消息最终消费的时间"),
                    RetryCount = table.Column<int>(type: "int", nullable: false, comment: "手工重试的次数"),
                    FinalExecuteTime = table.Column<int>(type: "int", nullable: false, comment: "最终执行耗时：ms"),
                    RemoteIPAddr = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false, comment: "远程IP地址")
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MQActionAuditLog", x => x.Id);
                },
                comment: "MQAction审计日志")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "Index_MQAction_Action",
                table: "MQActionAuditLog",
                column: "Action");

            migrationBuilder.CreateIndex(
                name: "Index_MQAction_Exchange_QueueName",
                table: "MQActionAuditLog",
                columns: new[] { "Exchange", "QueueName" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MQActionAuditLog");
        }
    }
}
