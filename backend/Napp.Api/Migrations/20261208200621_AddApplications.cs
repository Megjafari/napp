using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Napp.Api.Migrations
{
    public partial class AddApplications : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "AppliedAt",
                table: "Jobs",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApplyEmail",
                table: "Jobs",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApplyUrl",
                table: "Jobs",
                type: "text",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AppliedAt",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "ApplyEmail",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "ApplyUrl",
                table: "Jobs");
        }
    }
}
