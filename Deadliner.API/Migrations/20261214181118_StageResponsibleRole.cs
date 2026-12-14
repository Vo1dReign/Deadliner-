using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Deadliner.API.Migrations
{
    /// <inheritdoc />
    public partial class StageResponsibleRole : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Keep the legacy FK for rollback. Explicit role choices take precedence.
            migrationBuilder.Sql("""
                UPDATE e SET IdRoliOtvetstvennogo = e.RolOtvetstvennogoId
                FROM EtapYProizvodstva e
                WHERE e.IdRoliOtvetstvennogo IS NULL AND e.RolOtvetstvennogoId IS NOT NULL;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_EtapYProizvodstva_IdRoliOtvetstvennogo",
                table: "EtapYProizvodstva",
                column: "IdRoliOtvetstvennogo");

            migrationBuilder.AddForeignKey(
                name: "FK_EtapYProizvodstva_Roli_IdRoliOtvetstvennogo",
                table: "EtapYProizvodstva",
                column: "IdRoliOtvetstvennogo",
                principalTable: "Roli",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EtapYProizvodstva_Roli_IdRoliOtvetstvennogo",
                table: "EtapYProizvodstva");

            migrationBuilder.DropIndex(
                name: "IX_EtapYProizvodstva_IdRoliOtvetstvennogo",
                table: "EtapYProizvodstva");

            migrationBuilder.Sql("UPDATE EtapYProizvodstva SET RolOtvetstvennogoId = IdRoliOtvetstvennogo");
        }
    }
}
