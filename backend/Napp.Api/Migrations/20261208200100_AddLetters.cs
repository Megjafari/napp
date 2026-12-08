using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Napp.Api.Migrations
{
    public partial class AddLetters : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Letter",
                table: "Jobs",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LetterRequestedAt",
                table: "Jobs",
                type: "timestamp with time zone",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Letter",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "LetterRequestedAt",
                table: "Jobs");
        }
    }
}
