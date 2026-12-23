using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hub.Migrations.Migraciones
{
    /// <inheritdoc />
    public partial class Auth03Coverages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CoverageId",
                table: "SECURITY_EVENT",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "COVERAGE",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CoveredAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DelegateAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedByAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RevokedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RevokedByAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_COVERAGE", x => x.Id);
                    table.CheckConstraint("CK_COVERAGE_Dates", "[StartDate] <= [EndDate]");
                    table.CheckConstraint("CK_COVERAGE_Participants", "[CoveredAccountId] <> [DelegateAccountId]");
                    table.CheckConstraint("CK_COVERAGE_Revocation", "([RevokedAtUtc] IS NULL AND [RevokedByAccountId] IS NULL) OR ([RevokedAtUtc] IS NOT NULL AND [RevokedByAccountId] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_COVERAGE_APP_USER_CoveredAccountId",
                        column: x => x.CoveredAccountId,
                        principalTable: "APP_USER",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_COVERAGE_APP_USER_CreatedByAccountId",
                        column: x => x.CreatedByAccountId,
                        principalTable: "APP_USER",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_COVERAGE_APP_USER_DelegateAccountId",
                        column: x => x.DelegateAccountId,
                        principalTable: "APP_USER",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_COVERAGE_APP_USER_RevokedByAccountId",
                        column: x => x.RevokedByAccountId,
                        principalTable: "APP_USER",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "COVERAGE_CHANGE",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CoverageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Action = table.Column<int>(type: "int", nullable: false),
                    PreviousStartDate = table.Column<DateOnly>(type: "date", nullable: true),
                    PreviousEndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    NewStartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    NewEndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    SecurityEventId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_COVERAGE_CHANGE", x => x.Id);
                    table.ForeignKey(
                        name: "FK_COVERAGE_CHANGE_APP_USER_ActorAccountId",
                        column: x => x.ActorAccountId,
                        principalTable: "APP_USER",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_COVERAGE_CHANGE_COVERAGE_CoverageId",
                        column: x => x.CoverageId,
                        principalTable: "COVERAGE",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_COVERAGE_CHANGE_SECURITY_EVENT_SecurityEventId",
                        column: x => x.SecurityEventId,
                        principalTable: "SECURITY_EVENT",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SECURITY_EVENT_CoverageId",
                table: "SECURITY_EVENT",
                column: "CoverageId");

            migrationBuilder.CreateIndex(
                name: "IX_COVERAGE_CoveredAccountId",
                table: "COVERAGE",
                column: "CoveredAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_COVERAGE_CreatedAt_Id",
                table: "COVERAGE",
                columns: new[] { "CreatedAtUtc", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_COVERAGE_CreatedByAccountId",
                table: "COVERAGE",
                column: "CreatedByAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_COVERAGE_Delegate_Portfolio_Dates",
                table: "COVERAGE",
                columns: new[] { "DelegateAccountId", "CoveredAccountId", "StartDate", "EndDate" });

            migrationBuilder.CreateIndex(
                name: "IX_COVERAGE_RevokedByAccountId",
                table: "COVERAGE",
                column: "RevokedByAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_COVERAGE_CHANGE_ActorAccountId",
                table: "COVERAGE_CHANGE",
                column: "ActorAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_COVERAGE_CHANGE_Coverage_OccurredAt",
                table: "COVERAGE_CHANGE",
                columns: new[] { "CoverageId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_COVERAGE_CHANGE_SecurityEventId",
                table: "COVERAGE_CHANGE",
                column: "SecurityEventId");

            migrationBuilder.AddForeignKey(
                name: "FK_SECURITY_EVENT_COVERAGE_CoverageId",
                table: "SECURITY_EVENT",
                column: "CoverageId",
                principalTable: "COVERAGE",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SECURITY_EVENT_COVERAGE_CoverageId",
                table: "SECURITY_EVENT");

            migrationBuilder.DropTable(
                name: "COVERAGE_CHANGE");

            migrationBuilder.DropTable(
                name: "COVERAGE");

            migrationBuilder.DropIndex(
                name: "IX_SECURITY_EVENT_CoverageId",
                table: "SECURITY_EVENT");

            migrationBuilder.DropColumn(
                name: "CoverageId",
                table: "SECURITY_EVENT");
        }
    }
}
