using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuraLearn.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddLandingSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Fila única de contenido editable de la landing (mismo patrón que
            // booking_rules). Sin seed: el contenido por defecto vive en
            // LandingContentDefaults.SeedJson y el servicio lo sirve mientras la
            // fila no exista, así la migración no arrastra un JSON enorme.
            migrationBuilder.CreateTable(
                name: "landing_settings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    content = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_landing_settings", x => x.id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "landing_settings");
        }
    }
}

// ROLLBACK MANUAL (2026-12-02 · AddLandingSettings)
//
// La migración solo crea una tabla nueva y no toca datos existentes: el Down()
// (DropTable) es suficiente y no destructivo para el resto del esquema.
//
// Si hay que revertirla sin tooling de EF, en PostgreSQL:
//
//   BEGIN;
//   DROP TABLE IF EXISTS landing_settings;
//   DELETE FROM "__EFMigrationsHistory"
//    WHERE "MigrationId" = '20261203015724_AddLandingSettings';
//   COMMIT;
//
// Efecto en la aplicación: GET /api/landing sigue respondiendo (sirve
// LandingContentDefaults.SeedJson) y PUT /api/admin/landing fallaría con 42P01
// hasta recrear la tabla. No hay datos de negocio que se pierdan.
