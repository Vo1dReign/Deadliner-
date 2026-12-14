using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Deadliner.API.Migrations
{
    /// <inheritdoc />
    public partial class OrderPaymentDate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "DataOplaty",
                table: "Zakazy",
                type: "date",
                nullable: true);

            // Earlier installations may already have these columns outside EF migrations.
            foreach (var column in new[] { "MontazhSbor", "NomerDogovora", "NomerZakaza" })
            {
                migrationBuilder.Sql($"IF COL_LENGTH('Zakazy', '{column}') IS NULL ALTER TABLE [Zakazy] ADD [{column}] nvarchar(max) NULL;");
            }
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "DataOplaty", table: "Zakazy");
        }
    }
}
