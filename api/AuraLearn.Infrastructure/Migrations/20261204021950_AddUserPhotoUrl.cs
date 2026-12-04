using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuraLearn.Infrastructure.Migrations
{
    /// <summary>
    /// Foto de perfil del usuario tomada del claim <c>picture</c> del ID token de
    /// Google (Firebase), que el backend ya verifica antes de persistirla.
    /// Solo agrega la columna: no toca datos existentes (las cuentas actuales
    /// quedan con <c>photo_url</c> nulo y la UI cae a las iniciales).
    /// </summary>
    public partial class AddUserPhotoUrl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "photo_url",
                table: "users",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "photo_url",
                table: "users");
        }
    }

    // ROLLBACK MANUAL
    // Si no se puede usar `dotnet ef database update <MigraciónAnterior>`, revertir a mano:
    //
    //   -- 1) Quitar la columna (elimina las fotos de Google guardadas: se
    //   --    recuperan solas en el siguiente login con Google).
    //   ALTER TABLE users DROP COLUMN IF EXISTS photo_url;
    //
    //   -- 2) Marcar la migración como no aplicada para que EF pueda reaplicarla.
    //   DELETE FROM "__EFMigrationsHistory"
    //   WHERE "MigrationId" = '20261204021950_AddUserPhotoUrl';
}
