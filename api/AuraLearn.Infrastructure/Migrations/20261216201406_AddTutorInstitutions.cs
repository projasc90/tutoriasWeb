using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuraLearn.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTutorInstitutions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Multi-institución: `institutions` text[] reemplaza a la columna única
            // `university` (los tutores pueden declarar hasta 5 centros).
            migrationBuilder.AddColumn<List<string>>(
                name: "institutions",
                table: "tutors",
                type: "text[]",
                nullable: false,
                defaultValue: new List<string>());

            // Backfill: cada tutor conserva su institución actual como primer elemento.
            migrationBuilder.Sql(
                "UPDATE tutors SET institutions = ARRAY[university] " +
                "WHERE university IS NOT NULL AND university <> '';");

            migrationBuilder.DropIndex(
                name: "ix_tutors_university_rating",
                table: "tutors");

            migrationBuilder.DropColumn(
                name: "university",
                table: "tutors");

            // Se descartaron los `UpdateData` sobre seeds (approach_items/subjects)
            // que propone el scaffolding: es el drift conocido (GOTCHA-025/ADR-012).
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "university",
                table: "tutors",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            // Reconstruye el valor único con el primer elemento de la lista.
            migrationBuilder.Sql(
                "UPDATE tutors SET university = COALESCE(NULLIF(institutions[1], ''), 'Otro');");

            migrationBuilder.AlterColumn<string>(
                name: "university",
                table: "tutors",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_tutors_university_rating",
                table: "tutors",
                columns: new[] { "university", "rating" });

            migrationBuilder.DropColumn(
                name: "institutions",
                table: "tutors");
        }
    }
}

// ROLLBACK MANUAL (verificar antes de ejecutar en producción)
// -----------------------------------------------------------------------------
// Down() descarta las instituciones adicionales de los tutores con más de un
// centro: solo sobrevive la primera (institutions[1]). Hacer backup antes si ya
// hay datos multi-institución:
//
//   COPY (SELECT id, institutions FROM tutors WHERE cardinality(institutions) > 1)
//        TO '/tmp/tutors_institutions_backup.csv' CSV HEADER;
//
// Pasos manuales si se prefiere no depender de EF:
//
//   BEGIN;
//   ALTER TABLE tutors ADD COLUMN university varchar(100);
//   UPDATE tutors SET university = COALESCE(NULLIF(institutions[1], ''), 'Otro');
//   ALTER TABLE tutors ALTER COLUMN university SET NOT NULL;
//   ALTER TABLE tutors DROP COLUMN institutions;
//   CREATE INDEX ix_tutors_university_rating ON tutors (university, rating);
//   DELETE FROM "__EFMigrationsHistory"
//    WHERE "MigrationId" = '20261216201406_AddTutorInstitutions';
//   COMMIT;
