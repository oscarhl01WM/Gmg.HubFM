using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hub.Migrations.Migraciones
{
    /// <inheritdoc />
    public partial class Tip01ActivityTypes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ACTIVITY_TYPE",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    InternalName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PropertyType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    NormalizedName = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false, collation: "Latin1_General_100_BIN2"),
                    NormalizedInternalName = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false, collation: "Latin1_General_100_BIN2"),
                    SpecialProperties = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ACTIVITY_TYPE", x => x.Id);
                    table.CheckConstraint("CK_ACTIVITY_TYPE_SpecialProperties_Json", "ISJSON([SpecialProperties]) = 1");
                });

            migrationBuilder.CreateTable(
                name: "REMOTE_PROPERTY_RESERVATION",
                columns: table => new
                {
                    NormalizedInternalName = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false, collation: "Latin1_General_100_BIN2"),
                    ActivityTypeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InternalName = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_REMOTE_PROPERTY_RESERVATION", x => x.NormalizedInternalName);
                    table.ForeignKey(
                        name: "FK_REMOTE_PROPERTY_RESERVATION_ACTIVITY_TYPE_ActivityTypeId",
                        column: x => x.ActivityTypeId,
                        principalTable: "ACTIVITY_TYPE",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "UX_ACTIVITY_TYPE_NormalizedInternalName",
                table: "ACTIVITY_TYPE",
                column: "NormalizedInternalName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ACTIVITY_TYPE_NormalizedName",
                table: "ACTIVITY_TYPE",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_REMOTE_PROPERTY_RESERVATION_ActivityTypeId",
                table: "REMOTE_PROPERTY_RESERVATION",
                column: "ActivityTypeId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "REMOTE_PROPERTY_RESERVATION");

            migrationBuilder.DropTable(
                name: "ACTIVITY_TYPE");
        }
    }
}
