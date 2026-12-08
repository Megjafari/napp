using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Napp.Api.Migrations
{
    public partial class AddNotifiedAt : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "NotifiedAt",
                table: "Jobs",
                type: "timestamp with time zone",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NotifiedAt",
                table: "Jobs");
        }
    }
}
