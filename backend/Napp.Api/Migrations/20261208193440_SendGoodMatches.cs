using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Napp.Api.Migrations
{
    public partial class SendGoodMatches : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""UPDATE "Jobs" SET "NotifiedAt" = NULL""");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
