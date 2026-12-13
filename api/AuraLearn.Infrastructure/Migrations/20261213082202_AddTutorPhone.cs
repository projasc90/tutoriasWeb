using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuraLearn.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTutorPhone : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Teléfono de contacto y de cobro (SINPE Móvil) del tutor. Nullable:
            // los perfiles creados antes del campo no lo tienen y el alta actual lo
            // exige, así que se completa la próxima vez que el tutor edite su perfil.
            migrationBuilder.AddColumn<string>(
                name: "phone",
                table: "tutors",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            // Se descartaron los 12 `UpdateData` sobre `tutors` (approach_items,
            // subjects) que propuso el scaffolding: es el drift conocido de la
            // migración de perfil (ADR-012). Aquí solo se añade la columna nueva.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "phone",
                table: "tutors");
        }
    }
}

// ROLLBACK MANUAL (verificar antes de ejecutar en producción)
// -----------------------------------------------------------------------------
// Down() borra el número de SINPE del tutor. No hay dinero implicado: el registro
// de los giros ya hechos vive en `tutor_payout_batches.phone`, así que lo único
// que se pierde es el dato de contacto del perfil.
// Si hay que conservarlo antes de revertir:
//
//   COPY (SELECT id, name, phone FROM tutors WHERE phone IS NOT NULL)
//        TO '/tmp/tutors_phone_backup.csv' CSV HEADER;
//
// Pasos manuales si se prefiere no depender de EF:
//
//   BEGIN;
//   ALTER TABLE tutors DROP COLUMN IF EXISTS phone;
//   DELETE FROM "__EFMigrationsHistory"
//    WHERE "MigrationId" = '20261213082202_AddTutorPhone';
//   COMMIT;
