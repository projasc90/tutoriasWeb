using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuraLearn.Infrastructure.Migrations
{
    /// <summary>
    /// Canal de sesión (ADR-017): columnas del enlace de Google Meet en la reserva.
    ///
    /// Solo añade cuatro columnas nullable; las reservas previas a la integración
    /// quedan con <c>meet_link</c> nulo hasta que se confirme el pago o el Admin
    /// pulse «Generar enlace».
    ///
    /// NOTA: el scaffolding de EF propuso además 24 <c>UpdateData</c> sobre
    /// <c>tutors.subjects</c>. Se eliminaron a propósito: es el drift conocido de
    /// seed (ADR-012), no parte de este cambio, y habría reescrito filas reales.
    /// </summary>
    public partial class AddReservationMeetLink : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "meet_link",
                table: "reservations",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "meet_event_id",
                table: "reservations",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "meet_created_at",
                table: "reservations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "meet_sync_error",
                table: "reservations",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "meet_sync_error", table: "reservations");
            migrationBuilder.DropColumn(name: "meet_created_at", table: "reservations");
            migrationBuilder.DropColumn(name: "meet_event_id", table: "reservations");
            migrationBuilder.DropColumn(name: "meet_link", table: "reservations");
        }
    }
}

// ROLLBACK MANUAL (2026-12-02 · AddReservationMeetLink)
//
// Solo añade columnas nullable; el Down() (DropColumn) revierte el esquema.
// Los eventos ya creados en Google Calendar NO se borran al revertir la
// migración: quedan en el calendario del organizador.
//
// Si hay que revertirla sin tooling de EF, en PostgreSQL:
//
//   BEGIN;
//   ALTER TABLE reservations DROP COLUMN IF EXISTS meet_link;
//   ALTER TABLE reservations DROP COLUMN IF EXISTS meet_event_id;
//   ALTER TABLE reservations DROP COLUMN IF EXISTS meet_created_at;
//   ALTER TABLE reservations DROP COLUMN IF EXISTS meet_sync_error;
//   DELETE FROM "__EFMigrationsHistory"
//    WHERE "MigrationId" = '20261203031631_AddReservationMeetLink';
//   COMMIT;
//
// Efecto en la aplicación: el canal de sesión desaparece del contrato. Con el
// código nuevo en producción, las escrituras fallarían con 42703 (column does
// not exist): la reversión debe ser atómica con el despliegue anterior.
