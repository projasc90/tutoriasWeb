using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuraLearn.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddUserPhone : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "phone",
                table: "users",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            // Se descartaron los 12 `UpdateData` sobre `tutors` (approach_items,
            // subjects) que propuso el scaffolding: es el drift conocido de la
            // migración de perfil (ADR-012). Aquí solo se añade la columna nueva.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "phone",
                table: "users");
        }
    }
}

// ROLLBACK MANUAL (verificar antes de ejecutar en producción)
// -----------------------------------------------------------------------------
// Down() borra el teléfono de contacto de TODOS los usuarios. No hay dinero
// implicado: el número de cobro del tutor vive en `tutors.phone` y los giros ya
// hechos en `tutor_payout_batches.phone`.
// Si hay que conservarlo antes de revertir:
//
//   COPY (SELECT id, email, phone FROM users WHERE phone IS NOT NULL)
//        TO '/tmp/users_phone_backup.csv' CSV HEADER;
//
// Pasos manuales si se prefiere no depender de EF:
//
//   BEGIN;
//   ALTER TABLE users DROP COLUMN IF EXISTS phone;
//   DELETE FROM "__EFMigrationsHistory"
//    WHERE "MigrationId" = '20261214222933_AddUserPhone';
//   COMMIT;

