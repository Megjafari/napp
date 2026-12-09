using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Napp.Api.Migrations
{
    public partial class AddApplicationStatus : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "Jobs",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StatusHistory",
                table: "Jobs",
                type: "jsonb",
                nullable: true);

            migrationBuilder.Sql("""UPDATE "Jobs" SET "Status" = 'applied', "StatusHistory" = jsonb_build_array(jsonb_build_object('Status', 'applied', 'At', "AppliedAt")) WHERE "AppliedAt" IS NOT NULL""");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Status",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "StatusHistory",
                table: "Jobs");
        }
    }
}
