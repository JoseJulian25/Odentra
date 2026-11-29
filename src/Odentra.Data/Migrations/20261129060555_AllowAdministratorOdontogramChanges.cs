using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Odentra.Data.Migrations
{
    /// <inheritdoc />
    public partial class AllowAdministratorOdontogramChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "OdontologoId",
                table: "RegistrosOdontograma",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "OdontologoId",
                table: "HistorialOdontograma",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                IF EXISTS (SELECT 1 FROM [RegistrosOdontograma] WHERE [OdontologoId] IS NULL)
                   OR EXISTS (SELECT 1 FROM [HistorialOdontograma] WHERE [OdontologoId] IS NULL)
                BEGIN
                    ;THROW 51000, 'No se puede revertir esta migración mientras existan cambios de Administrador sin odontólogo asociado.', 1;
                END;
                """);

            migrationBuilder.AlterColumn<int>(
                name: "OdontologoId",
                table: "RegistrosOdontograma",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "OdontologoId",
                table: "HistorialOdontograma",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
