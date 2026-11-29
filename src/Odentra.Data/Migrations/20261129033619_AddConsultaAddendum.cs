using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Odentra.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddConsultaAddendum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConsultasAddendas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ConsultaClinicaId = table.Column<int>(type: "int", nullable: false),
                    Texto = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UsuarioId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConsultasAddendas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ConsultasAddendas_ConsultasClinicas_ConsultaClinicaId",
                        column: x => x.ConsultaClinicaId,
                        principalTable: "ConsultasClinicas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ConsultasAddendas_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConsultasAddendas_ConsultaClinicaId_Fecha",
                table: "ConsultasAddendas",
                columns: new[] { "ConsultaClinicaId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_ConsultasAddendas_UsuarioId",
                table: "ConsultasAddendas",
                column: "UsuarioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConsultasAddendas");
        }
    }
}
