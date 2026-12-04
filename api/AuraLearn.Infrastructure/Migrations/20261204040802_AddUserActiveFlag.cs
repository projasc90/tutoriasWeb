using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuraLearn.Infrastructure.Migrations
{
    /// <summary>
    /// Cuentas desactivables: el Admin puede suspender a un estudiante o tutor y
    /// reactivarlo después. Solo agrega columnas (sin tocar datos): las cuentas
    /// existentes quedan activas por el <c>defaultValue: true</c>.
    /// </summary>
    public partial class AddUserActiveFlag : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "is_active",
                table: "users",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "deactivated_at",
                table: "users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "deactivation_reason",
                table: "users",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_users_is_active",
                table: "users",
                column: "is_active");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_users_is_active",
                table: "users");

            migrationBuilder.DropColumn(
                name: "is_active",
                table: "users");

            migrationBuilder.DropColumn(
                name: "deactivated_at",
                table: "users");

            migrationBuilder.DropColumn(
                name: "deactivation_reason",
                table: "users");
        }
    }

    // ROLLBACK MANUAL
    // Si no se puede usar `dotnet ef database update <MigraciónAnterior>`, revertir a mano:
    //
    //   -- 1) Quitar el índice y las columnas. Perder el motivo y la fecha de
    //   --    desactivación es aceptable: al reaplicar, todas las cuentas quedan
    //   --    activas (defaultValue: true) y habría que volver a suspenderlas.
    //   DROP INDEX IF EXISTS ix_users_is_active;
    //   ALTER TABLE users DROP COLUMN IF EXISTS is_active;
    //   ALTER TABLE users DROP COLUMN IF EXISTS deactivated_at;
    //   ALTER TABLE users DROP COLUMN IF EXISTS deactivation_reason;
    //
    //   -- 2) Marcar la migración como no aplicada para que EF pueda reaplicarla.
    //   DELETE FROM "__EFMigrationsHistory"
    //   WHERE "MigrationId" = '20261204040802_AddUserActiveFlag';
}
