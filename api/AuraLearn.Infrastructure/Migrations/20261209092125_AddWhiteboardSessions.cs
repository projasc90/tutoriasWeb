using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuraLearn.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddWhiteboardSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "whiteboard_sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    reservation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    room_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    closed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    stroke_count = table.Column<int>(type: "integer", nullable: false),
                    event_count = table.Column<int>(type: "integer", nullable: false),
                    events = table.Column<string>(type: "jsonb", nullable: false),
                    closed_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_whiteboard_sessions", x => x.id);
                    table.ForeignKey(
                        name: "fk_whiteboard_sessions_reservations_reservation_id",
                        column: x => x.reservation_id,
                        principalTable: "reservations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_whiteboard_sessions_reservation",
                table: "whiteboard_sessions",
                column: "reservation_id");

            migrationBuilder.CreateIndex(
                name: "ux_whiteboard_sessions_room_id",
                table: "whiteboard_sessions",
                column: "room_id",
                unique: true);

            // Se descartaron las 24 `UpdateData` sobre `tutors` (approach_items,
            // subjects) que propuso el scaffolding: es el drift conocido de la
            // migración de perfil (ADR-012) y aquí solo se crea la tabla nueva.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Los índices caen con la tabla.
            migrationBuilder.DropTable(name: "whiteboard_sessions");
        }
    }
}

// ROLLBACK MANUAL (verificar antes de ejecutar en producción)
// -----------------------------------------------------------------------------
// Down() borra los cierres de pizarra que el usuario ya generó. Si hace falta
// conservarlos antes de revertir:
//
//   COPY (SELECT id, reservation_id, room_id, closed_at, stroke_count, event_count,
//                closed_by_user_id, created_at, events::text
//         FROM whiteboard_sessions)
//        TO '/tmp/whiteboard_sessions_backup.csv' CSV HEADER;
//
// Pasos manuales si se prefiere no depender de EF:
//
//   BEGIN;
//   DROP TABLE IF EXISTS whiteboard_sessions;
//   DELETE FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261209092125_AddWhiteboardSessions';
//   COMMIT;
//
// El uso de esta tabla es aditivo: si se revierte, la pizarra deja de poder
// cerrarse (el endpoint responde 500 al insertar), pero reservas, pagos y el
// resto del producto siguen intactos.
