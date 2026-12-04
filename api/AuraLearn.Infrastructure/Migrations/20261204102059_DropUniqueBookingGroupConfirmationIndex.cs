using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuraLearn.Infrastructure.Migrations
{
    /// <summary>
    /// Elimina `ux_reservations_group_confirmation`, un índice **único sobre
    /// `booking_group_id`** que rompía el envío del comprobante de un bloque.
    ///
    /// El error: un bloque comparte un único comprobante y ese número se escribe en
    /// **todas** sus reservas (para que el estudiante vea la misma referencia en cada
    /// sesión). Con un único parcial sobre `booking_group_id`, la primera fila del
    /// grupo lo ocupaba y la segunda violaba el índice → `23505 duplicate key` → 500
    /// en `POST /api/reservations/{id}/comprobante`.
    ///
    /// La unicidad del número de confirmación entre pagos distintos **no** se pierde:
    /// `SubmitComprobanteAsync` busca el número en cualquier reserva antes de escribir
    /// y devuelve 409 si pertenece a otro pago (comparando por `booking_group_id`,
    /// para permitir el reenvío dentro del mismo bloque). Las reservas sueltas siguen
    /// cubiertas por `ux_reservations_confirmation_number` (parcial, `IS NULL`).
    /// </summary>
    public partial class DropUniqueBookingGroupConfirmationIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_reservations_group_confirmation",
                table: "reservations");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Recrearlo reintroduciría el bug: solo tiene sentido si se quiere
            // volver al estado roto a propósito (por ejemplo en una prueba).
            migrationBuilder.CreateIndex(
                name: "ux_reservations_group_confirmation",
                table: "reservations",
                column: "booking_group_id",
                unique: true,
                filter: "booking_group_id IS NOT NULL AND confirmation_number IS NOT NULL");
        }
    }

    // ROLLBACK MANUAL
    // Si no se puede usar `dotnet ef database update <MigraciónAnterior>`, revertir a mano:
    //
    //   -- AVISO: recrear este índice vuelve a romper el comprobante de los bloques
    //   --        que ya tienen el número escrito en más de una reserva. Solo se
    //   --        revierte si se va a deshacer también esa lógica.
    //   DROP INDEX IF EXISTS ux_reservations_group_confirmation;
    //
    //   -- Marcar la migración como no aplicada para que EF pueda reaplicarla.
    //   DELETE FROM "__EFMigrationsHistory"
    //   WHERE "MigrationId" = '20261204102059_DropUniqueBookingGroupConfirmationIndex';
}
