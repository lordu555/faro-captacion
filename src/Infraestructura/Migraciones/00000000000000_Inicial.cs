using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infraestructura.Migraciones
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Campana",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    AnuncianteCodigo = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Canal = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    FechaInicio = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaFin = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Campana", x => x.Id);
                    table.UniqueConstraint("AK_Campana_Id_AnuncianteCodigo", x => new { x.Id, x.AnuncianteCodigo });
                });

            migrationBuilder.CreateTable(
                name: "Prospecto",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AnuncianteCodigo = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    CorreoNormalizado = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false, collation: "Latin1_General_100_BIN2"),
                    CampanaOrigenId = table.Column<int>(type: "int", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Celular = table.Column<string>(type: "char(10)", unicode: false, fixedLength: true, maxLength: 10, nullable: true),
                    FechaRegistro = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    VersionPolitica = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    FechaAceptacion = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    Interacciones = table.Column<int>(type: "int", nullable: false),
                    UltimoEnvioId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Prospecto", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Prospecto_Campana_CampanaOrigenId_AnuncianteCodigo",
                        columns: x => new { x.CampanaOrigenId, x.AnuncianteCodigo },
                        principalTable: "Campana",
                        principalColumns: new[] { "Id", "AnuncianteCodigo" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "UX_Campana_Codigo",
                table: "Campana",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Prospecto_Listado",
                table: "Prospecto",
                columns: new[] { "CampanaOrigenId", "FechaRegistro", "Id" },
                descending: new[] { false, true, true })
                .Annotation("SqlServer:Include", new[] { "Nombre", "CorreoNormalizado", "Celular", "Interacciones" });

            migrationBuilder.CreateIndex(
                name: "UX_Prospecto_Anunciante_Correo",
                table: "Prospecto",
                columns: new[] { "AnuncianteCodigo", "CorreoNormalizado" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Prospecto");

            migrationBuilder.DropTable(
                name: "Campana");
        }
    }
}
