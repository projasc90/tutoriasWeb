using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuraLearn.Infrastructure.Migrations
{
    /// <summary>
    /// Liquidación de sesiones completadas al tutor por SINPE (ADR-019).
    ///
    /// <list type="bullet">
    ///   <item><b>tutor_payout_batches</b>: un giro (número de confirmación, monto y
    ///   comprobante adjunto). El número es único: un reintento no paga dos veces.</item>
    ///   <item><b>tutor_payout_items</b>: las sesiones incluidas en el giro; una
    ///   reserva solo puede liquidarse una vez.</item>
    ///   <item><b>wallet_entries.payout_batch_id</b>: enlaza los créditos <c>TutorPayout</c>
    ///   con su giro (null = todavía pendiente de girar) y el débito del giro.</item>
    ///   <item><b>booking_rules.platform_commission_percent</b>: comisión de la
    ///   plataforma (null = 10 % por defecto). Solo aplica a sesiones que se
    ///   completen después: no se recalcula retroactivamente.</item>
    /// </list>
    ///
    /// El índice único parcial <c>ux_wallet_entries_tutor_payout_reservation</c> es
    /// el guardián real contra el doble pago al completar una sesión. Si en la BD
    /// existieran créditos duplicados de una misma reserva, la migración falla a
    /// propósito: hay que deduplicarlos antes (ver ROLLBACK MANUAL).
    /// </summary>
    public partial class AddTutorPayouts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // El índice simple anterior queda sustituido por ux_wallet_entries_tutor_payout_reservation
            // (único y parcial) más ix_wallet_entries_pending_payout.
            migrationBuilder.DropIndex(
                name: "IX_wallet_entries_reservation_id",
                table: "wallet_entries");

            migrationBuilder.AddColumn<Guid>(
                name: "payout_batch_id",
                table: "wallet_entries",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "platform_commission_percent",
                table: "booking_rules",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "tutor_payout_batches",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tutor_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tutor_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    total_crc = table.Column<int>(type: "integer", nullable: false),
                    confirmation_number = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    amount_crc = table.Column<int>(type: "integer", nullable: false),
                    phone = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    comprobante_storage_path = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    comprobante_file_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    comprobante_content_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    comprobante_size_bytes = table.Column<long>(type: "bigint", nullable: true),
                    notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tutor_payout_batches", x => x.id);
                    table.ForeignKey(
                        name: "fk_tutor_payout_batches_tutors_tutor_id",
                        column: x => x.tutor_id,
                        principalTable: "tutors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_tutor_payout_batches_users_tutor_user_id",
                        column: x => x.tutor_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tutor_payout_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    batch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reservation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    amount_crc = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tutor_payout_items", x => x.id);
                    table.ForeignKey(
                        name: "fk_tutor_payout_items_batches_batch_id",
                        column: x => x.batch_id,
                        principalTable: "tutor_payout_batches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_tutor_payout_items_reservations_reservation_id",
                        column: x => x.reservation_id,
                        principalTable: "reservations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_wallet_entries_payout_batch_id",
                table: "wallet_entries",
                column: "payout_batch_id");

            migrationBuilder.CreateIndex(
                name: "ix_wallet_entries_pending_payout",
                table: "wallet_entries",
                columns: new[] { "user_id", "reason", "payout_batch_id" });

            migrationBuilder.CreateIndex(
                name: "ux_wallet_entries_tutor_payout_reservation",
                table: "wallet_entries",
                column: "reservation_id",
                unique: true,
                filter: "reason = 3");

            migrationBuilder.CreateIndex(
                name: "ix_tutor_payout_batches_tutor_created",
                table: "tutor_payout_batches",
                columns: new[] { "tutor_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_tutor_payout_batches_tutor_user_id",
                table: "tutor_payout_batches",
                column: "tutor_user_id");

            migrationBuilder.CreateIndex(
                name: "ux_tutor_payout_batches_confirmation_number",
                table: "tutor_payout_batches",
                column: "confirmation_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tutor_payout_items_batch_id",
                table: "tutor_payout_items",
                column: "batch_id");

            migrationBuilder.CreateIndex(
                name: "ux_tutor_payout_items_reservation",
                table: "tutor_payout_items",
                column: "reservation_id",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_wallet_entries_payout_batches_payout_batch_id",
                table: "wallet_entries",
                column: "payout_batch_id",
                principalTable: "tutor_payout_batches",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_wallet_entries_payout_batches_payout_batch_id",
                table: "wallet_entries");

            migrationBuilder.DropTable(
                name: "tutor_payout_items");

            migrationBuilder.DropTable(
                name: "tutor_payout_batches");

            migrationBuilder.DropIndex(
                name: "IX_wallet_entries_payout_batch_id",
                table: "wallet_entries");

            migrationBuilder.DropIndex(
                name: "ix_wallet_entries_pending_payout",
                table: "wallet_entries");

            migrationBuilder.DropIndex(
                name: "ux_wallet_entries_tutor_payout_reservation",
                table: "wallet_entries");

            migrationBuilder.DropColumn(
                name: "payout_batch_id",
                table: "wallet_entries");

            migrationBuilder.DropColumn(
                name: "platform_commission_percent",
                table: "booking_rules");

            migrationBuilder.CreateIndex(
                name: "IX_wallet_entries_reservation_id",
                table: "wallet_entries",
                column: "reservation_id");
        }
    }

    // ROLLBACK MANUAL
    // Si no se puede usar `dotnet ef database update <MigraciónAnterior>`, revertir a mano:
    //
    //   -- 0) Antes de reaplicar esta migración, comprobar que no haya créditos
    //   --    TutorPayout duplicados por reserva (el índice único los rechaza):
    //   SELECT reservation_id, COUNT(*) FROM wallet_entries
    //   WHERE reason = 3 AND reservation_id IS NOT NULL
    //   GROUP BY reservation_id HAVING COUNT(*) > 1;
    //
    //   -- 1) Quitar FK, tablas y columnas. Esto borra el historial de giros y el
    //   --    enlace con el monedero: los créditos TutorPayout vuelven a quedar
    //   --    «pendientes de girar» en el panel.
    //   ALTER TABLE wallet_entries DROP CONSTRAINT IF EXISTS fk_wallet_entries_payout_batches_payout_batch_id;
    //   DROP TABLE IF EXISTS tutor_payout_items;
    //   DROP TABLE IF EXISTS tutor_payout_batches;
    //   DROP INDEX IF EXISTS ix_wallet_entries_pending_payout;
    //   DROP INDEX IF EXISTS ux_wallet_entries_tutor_payout_reservation;
    //   DROP INDEX IF EXISTS ix_wallet_entries_payout_batch_id;
    //   ALTER TABLE wallet_entries DROP COLUMN IF EXISTS payout_batch_id;
    //   ALTER TABLE booking_rules DROP COLUMN IF EXISTS platform_commission_percent;
    //   CREATE INDEX IF NOT EXISTS "IX_wallet_entries_reservation_id"
    //   ON wallet_entries (reservation_id);
    //
    //   -- 2) Marcar la migración como no aplicada para que EF pueda reaplicarla.
    //   DELETE FROM "__EFMigrationsHistory"
    //   WHERE "MigrationId" = '20261204042923_AddTutorPayouts';
}
