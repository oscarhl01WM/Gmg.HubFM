using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hub.Migrations.Migraciones
{
    /// <inheritdoc />
    public partial class Auth02AuthorizationAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "CanEditAcrossPortfolios",
                table: "APP_USER",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "SECURITY_EVENT",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Action = table.Column<int>(type: "int", nullable: false),
                    AuthorizationBasis = table.Column<int>(type: "int", nullable: true),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Outcome = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    TargetId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    TargetType = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SECURITY_EVENT", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SECURITY_EVENT_APP_USER_ActorAccountId",
                        column: x => x.ActorAccountId,
                        principalTable: "APP_USER",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SECURITY_EVENT_ActorAccountId",
                table: "SECURITY_EVENT",
                column: "ActorAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_SECURITY_EVENT_OccurredAtUtc",
                table: "SECURITY_EVENT",
                column: "OccurredAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_SECURITY_EVENT_Target",
                table: "SECURITY_EVENT",
                columns: new[] { "TargetType", "TargetId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "SECURITY_EVENT");
            migrationBuilder.DropColumn(name: "CanEditAcrossPortfolios", table: "APP_USER");
        }
    }
}
