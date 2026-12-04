using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Deadliner.API.Migrations
{
        public partial class AddFotoToSotrudnik : Migration
    {
                protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Foto",
                table: "Sotrudniki",
                type: "nvarchar(max)",
                nullable: true);
        }

                protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Foto",
                table: "Sotrudniki");
        }
    }
}
