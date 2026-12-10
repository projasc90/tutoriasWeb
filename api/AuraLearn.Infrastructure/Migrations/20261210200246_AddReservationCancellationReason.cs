using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuraLearn.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddReservationCancellationReason : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // El tutor puede cancelar una sesión, pero solo con justificación: ese
            // texto se guarda aquí. Null = la cancelación la hizo el estudiante.
            migrationBuilder.AddColumn<string>(
                name: "cancellation_reason",
                table: "reservations",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            // Se descartaron los 12 `UpdateData` sobre `tutors` (approach_items,
            // subjects) que propuso el scaffolding: es el drift conocido de la
            // migración de perfil (ADR-012) y aquí solo se añade la columna nueva.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "cancellation_reason",
                table: "reservations");
        }
    }
}

// ROLLBACK MANUAL (verificar antes de ejecutar en producción)
// -----------------------------------------------------------------------------
// Down() borra la justificación de las cancelaciones hechas por un tutor. Las
// reservas siguen canceladas y los reembolsos ya acreditados NO se revierten:
// solo se pierde el texto que explica el motivo. Si hay que conservarlo:
//
//   COPY (SELECT id, student_id, cancelled_at, cancellation_reason
//         FROM reservations
//         WHERE cancellation_reason IS NOT NULL)
//        TO '/tmp/reservations_cancellation_reason_backup.csv' CSV HEADER;
//
// Pasos manuales si se prefiere no depender de EF:
//
//   BEGIN;
//   ALTER TABLE reservations DROP COLUMN IF EXISTS cancellation_reason;
//   DELETE FROM "__EFMigrationsHistory"
//    WHERE "MigrationId" = '20261210200246_AddReservationCancellationReason';
//   COMMIT;
