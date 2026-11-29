using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Odentra.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddNoRequiereTratamientoConsulta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "NoRequiereTratamiento",
                table: "ConsultasClinicas",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NoRequiereTratamiento",
                table: "ConsultasClinicas");
        }
    }
}
