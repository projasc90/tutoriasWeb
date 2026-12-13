using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuraLearn.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPlatformServiceFee : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Cargo fijo de servicio congelado al reservar: 0 = la reserva no lo
            // pagó (todas las anteriores a esta migración).
            migrationBuilder.AddColumn<int>(
                name: "platform_fee_crc",
                table: "reservations",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // Regla editable por el Admin: monto del cargo y su descripción.
            // Null en ambas = sin cargo (el checkout no muestra la fila), que es
            // justo el estado de la fila singleton ya sembrada.
            migrationBuilder.AddColumn<int>(
                name: "platform_fee_crc",
                table: "booking_rules",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "platform_fee_description",
                table: "booking_rules",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            // Se descartaron los 13 `UpdateData` sobre `tutors` (approach_items,
            // subjects) y el de `booking_rules` que propuso el scaffolding: es el
            // drift conocido de la migración de perfil (ADR-012) y aquí solo se
            // añaden las columnas nuevas. El de booking_rules escribía null sobre
            // columnas que ya nacen NULL.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "platform_fee_description",
                table: "booking_rules");

            migrationBuilder.DropColumn(
                name: "platform_fee_crc",
                table: "booking_rules");

            migrationBuilder.DropColumn(
                name: "platform_fee_crc",
                table: "reservations");
        }
    }
}

// ROLLBACK MANUAL (verificar antes de ejecutar en producción)
// -----------------------------------------------------------------------------
// Down() borra el cargo fijo guardado en cada reserva y la regla que lo define.
// Las reservas ya cobradas NO se devuelven: el estudiante pagó ese monto y el
// comprobante lo respalda; lo que se pierde es el registro de cuánto era.
// Si hay que conservar el histórico para conciliar los ingresos:
//
//   COPY (SELECT id, price_crc, platform_fee_crc, confirmed_at, status
//         FROM reservations WHERE platform_fee_crc > 0)
//        TO '/tmp/reservations_platform_fee_backup.csv' CSV HEADER;
//
//   COPY (SELECT id, platform_fee_crc, platform_fee_description, updated_at
//         FROM booking_rules)
//        TO '/tmp/booking_rules_platform_fee_backup.csv' CSV HEADER;
//
// Pasos manuales si se prefiere no depender de EF:
//
//   BEGIN;
//   ALTER TABLE booking_rules DROP COLUMN IF EXISTS platform_fee_description;
//   ALTER TABLE booking_rules DROP COLUMN IF EXISTS platform_fee_crc;
//   ALTER TABLE reservations  DROP COLUMN IF EXISTS platform_fee_crc;
//   DELETE FROM "__EFMigrationsHistory"
//    WHERE "MigrationId" = '20261213014922_AddPlatformServiceFee';
//   COMMIT;
