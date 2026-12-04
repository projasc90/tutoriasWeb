using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuraLearn.Infrastructure.Migrations
{
    /// <summary>
    /// Bloque de sesiones continuas reservadas en una sola compra (ADR-021).
    ///
    /// <list type="bullet">
    ///   <item><b>reservations.booking_group_id</b>: null en una reserva suelta; un uuid
    ///   compartido por las N sesiones consecutivas de un mismo tutor.</item>
    ///   <item><b>ux_reservations_confirmation_number</b>: pasa a ser <b>parcial</b>
    ///   (<c>WHERE booking_group_id IS NULL</c>) para que el nº de un comprobante de
    ///   bloque no choque con el de una reserva suelta.</item>
    ///   <item><b>ux_reservations_group_confirmation</b>: dentro de un bloque el nº de
    ///   confirmación no se repite (un bloque = un comprobante SINPE).</item>
    /// </list>
    ///
    /// Solo agrega una columna nullable: las reservas existentes quedan sueltas y
    /// conservan exactamente el índice único de siempre.
    /// </summary>
    public partial class AddReservationBookingGroup : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "booking_group_id",
                table: "reservations",
                type: "uuid",
                nullable: true);

            // El único global deja de aplicar a las reservas de bloque.
            migrationBuilder.DropIndex(
                name: "ux_reservations_confirmation_number",
                table: "reservations");

            migrationBuilder.CreateIndex(
                name: "ux_reservations_confirmation_number",
                table: "reservations",
                column: "confirmation_number",
                unique: true,
                filter: "booking_group_id IS NULL");

            // Un bloque no puede tener dos comprobantes distintos.
            migrationBuilder.CreateIndex(
                name: "ux_reservations_group_confirmation",
                table: "reservations",
                column: "booking_group_id",
                unique: true,
                filter: "booking_group_id IS NOT NULL AND confirmation_number IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_reservations_group_confirmation",
                table: "reservations");

            migrationBuilder.DropIndex(
                name: "ux_reservations_confirmation_number",
                table: "reservations");

            migrationBuilder.CreateIndex(
                name: "ux_reservations_confirmation_number",
                table: "reservations",
                column: "confirmation_number",
                unique: true);

            migrationBuilder.DropColumn(
                name: "booking_group_id",
                table: "reservations");
        }
    }

    // ROLLBACK MANUAL
    // Si no se puede usar `dotnet ef database update <MigraciónAnterior>`, revertir a mano:
    //
    //   -- 0) Comprobar que no haya comprobantes repetidos entre bloques: al
    //   --    restaurar el único global, un nº usado por dos bloques distintos lo
    //   --    rompería. (Un bloque comparte nº a propósito, así que primero se
    //   --    desagrupa: cada reserva conserva su propio nº y el duplicado se anula.)
    //   UPDATE reservations SET confirmation_number = NULL
    //   WHERE booking_group_id IS NOT NULL
    //     AND id NOT IN (
    //       SELECT DISTINCT ON (booking_group_id) id FROM reservations
    //       WHERE booking_group_id IS NOT NULL ORDER BY booking_group_id, created_at
    //     );
    //
    //   SELECT confirmation_number, COUNT(*) FROM reservations
    //   WHERE confirmation_number IS NOT NULL
    //   GROUP BY confirmation_number HAVING COUNT(*) > 1;
    //
    //   -- 1) Quitar índices y columna.
    //   DROP INDEX IF EXISTS ux_reservations_group_confirmation;
    //   DROP INDEX IF EXISTS ux_reservations_confirmation_number;
    //   CREATE UNIQUE INDEX ux_reservations_confirmation_number
    //   ON reservations (confirmation_number);
    //   ALTER TABLE reservations DROP COLUMN IF EXISTS booking_group_id;
    //
    //   -- 2) Marcar la migración como no aplicada para que EF pueda reaplicarla.
    //   DELETE FROM "__EFMigrationsHistory"
    //   WHERE "MigrationId" = '20261204054015_AddReservationBookingGroup';
}
