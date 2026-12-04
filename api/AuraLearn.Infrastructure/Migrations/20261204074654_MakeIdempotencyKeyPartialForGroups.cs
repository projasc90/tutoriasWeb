using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuraLearn.Infrastructure.Migrations
{
    /// <summary>
    /// La clave de idempotencia pasa a ser única **solo para las reservas sueltas**.
    ///
    /// Motivo (ADR-021): las N reservas de un bloque de horas continuas comparten la
    /// misma clave de idempotencia (una sola compra, un solo comprobante), así que el
    /// índice único global las rechazaba. El único global también provocaba el error
    /// «22001 value too long for type character varying(100)»: la clave compuesta con
    /// los ids de los slots pasaba de 100 caracteres.
    ///
    /// La protección real contra el doble booking no es este índice, sino
    /// <c>ux_reservations_active_slot</c> (un slot, una reserva activa). La
    /// idempotencia del lado del cliente la resuelve
    /// <c>GetByBookingGroupKeyAsync</c>: con la misma clave se devuelve el bloque
    /// existente en vez de crear otro.
    /// </summary>
    public partial class MakeIdempotencyKeyPartialForGroups : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_reservations_idempotency_key",
                table: "reservations");

            migrationBuilder.CreateIndex(
                name: "ux_reservations_idempotency_key",
                table: "reservations",
                column: "idempotency_key",
                unique: true,
                filter: "booking_group_id IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_reservations_idempotency_key",
                table: "reservations");

            migrationBuilder.CreateIndex(
                name: "ux_reservations_idempotency_key",
                table: "reservations",
                column: "idempotency_key",
                unique: true);
        }
    }

    // ROLLBACK MANUAL
    // Si no se puede usar `dotnet ef database update <MigraciónAnterior>`, revertir a mano:
    //
    //   -- 0) AVISO: al volver al único global, las reservas de un bloque (que
    //   --    comparten clave) romperían el índice. Hay que desagrupar antes:
    //   --    (a) dar una clave propia a cada reserva del bloque, o
    //   --    (b) poner booking_group_id = NULL en las reservas del bloque.
    //   UPDATE reservations SET idempotency_key = id::text
    //   WHERE booking_group_id IS NOT NULL;
    //
    //   -- 1) Revertir el índice.
    //   DROP INDEX IF EXISTS ux_reservations_idempotency_key;
    //   CREATE UNIQUE INDEX ux_reservations_idempotency_key
    //   ON reservations (idempotency_key);
    //
    //   -- 2) Marcar la migración como no aplicada para que EF pueda reaplicarla.
    //   DELETE FROM "__EFMigrationsHistory"
    //   WHERE "MigrationId" = '20261204074654_MakeIdempotencyKeyPartialForGroups';
}
