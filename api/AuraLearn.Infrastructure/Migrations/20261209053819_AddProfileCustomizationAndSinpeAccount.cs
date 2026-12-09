using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuraLearn.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProfileCustomizationAndSinpeAccount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "approach_hidden",
                table: "tutors",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<List<string>>(
                name: "approach_items",
                table: "tutors",
                type: "text[]",
                nullable: false,
                defaultValue: new List<string>());

            migrationBuilder.AddColumn<string>(
                name: "approach_title",
                table: "tutors",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "reviews_hidden",
                table: "tutors",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "topics",
                table: "reservations",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "sinpe_account",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    receptor_phone = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    receptor_name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    payment_reason = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sinpe_account", x => x.id);
                });

            migrationBuilder.InsertData(
                table: "sinpe_account",
                columns: new[] { "id", "payment_reason", "receptor_name", "receptor_phone", "updated_at", "updated_by_user_id" },
                values: new object[] { new Guid("00000000-0000-0000-0000-000000000003"), "AURALEARN-TUTORIA", "TutHoras Centroamérica S.A.", "88888888", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3301"),
                columns: new[] { "approach_hidden", "approach_items", "approach_title", "reviews_hidden", "subjects" },
                values: new object[] { false, new List<string>(), null, false, new List<string> { "Cálculo I", "Cálculo II", "Álgebra Lineal", "EDOs" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3302"),
                columns: new[] { "approach_hidden", "approach_items", "approach_title", "reviews_hidden", "subjects" },
                values: new object[] { false, new List<string>(), null, false, new List<string> { "Python", "Algoritmos", "Estructuras de Datos", "IA" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3303"),
                columns: new[] { "approach_hidden", "approach_items", "approach_title", "reviews_hidden", "subjects" },
                values: new object[] { false, new List<string>(), null, false, new List<string> { "Física I", "Física II", "Termodinámica", "Mecánica" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3304"),
                columns: new[] { "approach_hidden", "approach_items", "approach_title", "reviews_hidden", "subjects" },
                values: new object[] { false, new List<string>(), null, false, new List<string> { "Química Orgánica", "Bioquímica", "Farmacología" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3305"),
                columns: new[] { "approach_hidden", "approach_items", "approach_title", "reviews_hidden", "subjects" },
                values: new object[] { false, new List<string>(), null, false, new List<string> { "Econometría", "Microeconomía", "Macroeconomía", "Finanzas" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3306"),
                columns: new[] { "approach_hidden", "approach_items", "approach_title", "reviews_hidden", "subjects" },
                values: new object[] { false, new List<string>(), null, false, new List<string> { "Biología Celular", "Genética", "Microbiología" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3307"),
                columns: new[] { "approach_hidden", "approach_items", "approach_title", "reviews_hidden", "subjects" },
                values: new object[] { false, new List<string>(), null, false, new List<string> { "Circuitos", "Electrónica", "Señales", "Control" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3308"),
                columns: new[] { "approach_hidden", "approach_items", "approach_title", "reviews_hidden", "subjects" },
                values: new object[] { false, new List<string>(), null, false, new List<string> { "Estadística", "Probabilidad", "R", "Análisis de Datos" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3309"),
                columns: new[] { "approach_hidden", "approach_items", "approach_title", "reviews_hidden", "subjects" },
                values: new object[] { false, new List<string>(), null, false, new List<string> { "Cálculo III", "Variable Compleja", "Topología" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3310"),
                columns: new[] { "approach_hidden", "approach_items", "approach_title", "reviews_hidden", "subjects" },
                values: new object[] { false, new List<string>(), null, false, new List<string> { "Inglés Académico", "TOEFL", "Redacción", "Español" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3311"),
                columns: new[] { "approach_hidden", "approach_items", "approach_title", "reviews_hidden", "subjects" },
                values: new object[] { false, new List<string>(), null, false, new List<string> { "Física Médica", "Radiología", "Protección Radiológica" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3312"),
                columns: new[] { "approach_hidden", "approach_items", "approach_title", "reviews_hidden", "subjects" },
                values: new object[] { false, new List<string>(), null, false, new List<string> { "Estática", "Resistencia", "Hormigón", "Diseño Estructural" } });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "sinpe_account");

            migrationBuilder.DropColumn(
                name: "approach_hidden",
                table: "tutors");

            migrationBuilder.DropColumn(
                name: "approach_items",
                table: "tutors");

            migrationBuilder.DropColumn(
                name: "approach_title",
                table: "tutors");

            migrationBuilder.DropColumn(
                name: "reviews_hidden",
                table: "tutors");

            migrationBuilder.DropColumn(
                name: "topics",
                table: "reservations");

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3301"),
                column: "subjects",
                value: new List<string> { "Cálculo I", "Cálculo II", "Álgebra Lineal", "EDOs" });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3302"),
                column: "subjects",
                value: new List<string> { "Python", "Algoritmos", "Estructuras de Datos", "IA" });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3303"),
                column: "subjects",
                value: new List<string> { "Física I", "Física II", "Termodinámica", "Mecánica" });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3304"),
                column: "subjects",
                value: new List<string> { "Química Orgánica", "Bioquímica", "Farmacología" });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3305"),
                column: "subjects",
                value: new List<string> { "Econometría", "Microeconomía", "Macroeconomía", "Finanzas" });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3306"),
                column: "subjects",
                value: new List<string> { "Biología Celular", "Genética", "Microbiología" });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3307"),
                column: "subjects",
                value: new List<string> { "Circuitos", "Electrónica", "Señales", "Control" });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3308"),
                column: "subjects",
                value: new List<string> { "Estadística", "Probabilidad", "R", "Análisis de Datos" });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3309"),
                column: "subjects",
                value: new List<string> { "Cálculo III", "Variable Compleja", "Topología" });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3310"),
                column: "subjects",
                value: new List<string> { "Inglés Académico", "TOEFL", "Redacción", "Español" });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3311"),
                column: "subjects",
                value: new List<string> { "Física Médica", "Radiología", "Protección Radiológica" });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3312"),
                column: "subjects",
                value: new List<string> { "Estática", "Resistencia", "Hormigón", "Diseño Estructural" });
        }
    }
}

// ROLLBACK MANUAL (verificar antes de ejecutar en producción)
// -----------------------------------------------------------------------------
// El método Down() revierte el esquema, pero borra datos que el usuario ya haya
// escrito. Si hace falta conservar lo que configuraron los tutores y el Admin,
// exportar primero:
//
//   COPY (SELECT id, approach_title, approach_items, approach_hidden, reviews_hidden FROM tutors)
//        TO '/tmp/tutors_approach_backup.csv' CSV HEADER;
//   COPY (SELECT id, topics FROM reservations WHERE topics IS NOT NULL)
//        TO '/tmp/reservations_topics_backup.csv' CSV HEADER;
//   COPY (SELECT * FROM sinpe_account) TO '/tmp/sinpe_account_backup.csv' CSV HEADER;
//
// Pasos manuales si se prefiere no depender de EF:
//
//   BEGIN;
//   ALTER TABLE reservations DROP COLUMN IF EXISTS topics;
//   ALTER TABLE tutors
//     DROP COLUMN IF EXISTS approach_hidden,
//     DROP COLUMN IF EXISTS approach_items,
//     DROP COLUMN IF EXISTS approach_title,
//     DROP COLUMN IF EXISTS reviews_hidden;
//   DROP TABLE IF EXISTS sinpe_account;
//   DELETE FROM "__EFMigrationsHistory"
//    WHERE "MigrationId" = '20261209053819_AddProfileCustomizationAndSinpeAccount';
//   COMMIT;
//
// Nota: si se restaura el backup, ejecutar los UPDATE/INSERT después del COMMIT.
