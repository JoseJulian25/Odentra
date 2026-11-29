using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Odentra.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddHistorialOdontograma : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HistorialOdontograma",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PacienteId = table.Column<int>(type: "int", nullable: false),
                    PiezaDentalId = table.Column<int>(type: "int", nullable: false),
                    EstadoAnterior = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    EstadoNuevo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Observaciones = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OdontologoId = table.Column<int>(type: "int", nullable: false),
                    ConsultaId = table.Column<int>(type: "int", nullable: true),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HistorialOdontograma", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HistorialOdontograma_ConsultasClinicas_ConsultaId",
                        column: x => x.ConsultaId,
                        principalTable: "ConsultasClinicas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HistorialOdontograma_Odontologos_OdontologoId",
                        column: x => x.OdontologoId,
                        principalTable: "Odontologos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HistorialOdontograma_Pacientes_PacienteId",
                        column: x => x.PacienteId,
                        principalTable: "Pacientes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HistorialOdontograma_PiezasDentales_PiezaDentalId",
                        column: x => x.PiezaDentalId,
                        principalTable: "PiezasDentales",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HistorialOdontograma_ConsultaId",
                table: "HistorialOdontograma",
                column: "ConsultaId");

            migrationBuilder.CreateIndex(
                name: "IX_HistorialOdontograma_OdontologoId",
                table: "HistorialOdontograma",
                column: "OdontologoId");

            migrationBuilder.CreateIndex(
                name: "IX_HistorialOdontograma_PacienteId_PiezaDentalId_Fecha",
                table: "HistorialOdontograma",
                columns: new[] { "PacienteId", "PiezaDentalId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_HistorialOdontograma_PiezaDentalId",
                table: "HistorialOdontograma",
                column: "PiezaDentalId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HistorialOdontograma");
        }
    }
}
