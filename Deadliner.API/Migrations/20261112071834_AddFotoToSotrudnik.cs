using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Deadliner.API.Migrations
{
        public partial class AddFotoToSotrudnik : Migration
    {
                protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Legacy databases can contain Foto without the EF history entry.
            migrationBuilder.Sql("""
                IF COL_LENGTH('dbo.Sotrudniki', 'Foto') IS NULL
                    ALTER TABLE [dbo].[Sotrudniki] ADD [Foto] nvarchar(max) NULL;
                """);
        }

                protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Foto",
                table: "Sotrudniki");
        }
    }
}
