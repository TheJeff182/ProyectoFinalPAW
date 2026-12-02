using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoFinalPAW.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddIsImported : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsImported",
                table: "ContentItems",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsImported",
                table: "ContentItems");
        }
    }
}
