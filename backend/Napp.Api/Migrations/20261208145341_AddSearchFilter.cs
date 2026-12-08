using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Napp.Api.Migrations
{
    public partial class AddSearchFilter : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Jobs",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.CreateTable(
                name: "SearchFilters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Regions = table.Column<List<string>>(type: "text[]", nullable: false),
                    IncludeRemote = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SearchFilters", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "SearchFilters",
                columns: new[] { "Id", "IncludeRemote", "Regions" },
                values: new object[] { 1, true, new List<string> { "zdoY_6u5_Krt" } });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SearchFilters");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Jobs");
        }
    }
}
