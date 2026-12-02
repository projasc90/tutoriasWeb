using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuraLearn.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddReviews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "reviews",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    reservation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tutor_id = table.Column<Guid>(type: "uuid", nullable: false),
                    student_id = table.Column<Guid>(type: "uuid", nullable: false),
                    stars = table.Column<int>(type: "integer", nullable: false),
                    comment = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reviews", x => x.id);
                    table.CheckConstraint("ck_reviews_stars_range", "stars BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "fk_reviews_reservations_reservation_id",
                        column: x => x.reservation_id,
                        principalTable: "reservations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_reviews_tutors_tutor_id",
                        column: x => x.tutor_id,
                        principalTable: "tutors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_reviews_users_student_id",
                        column: x => x.student_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3301"),
                columns: new[] { "rating", "reviews", "subjects" },
                values: new object[] { 0m, 0, new List<string> { "Cálculo I", "Cálculo II", "Álgebra Lineal", "EDOs" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3302"),
                columns: new[] { "rating", "reviews", "subjects" },
                values: new object[] { 0m, 0, new List<string> { "Python", "Algoritmos", "Estructuras de Datos", "IA" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3303"),
                columns: new[] { "rating", "reviews", "subjects" },
                values: new object[] { 0m, 0, new List<string> { "Física I", "Física II", "Termodinámica", "Mecánica" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3304"),
                columns: new[] { "rating", "reviews", "subjects" },
                values: new object[] { 0m, 0, new List<string> { "Química Orgánica", "Bioquímica", "Farmacología" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3305"),
                columns: new[] { "rating", "reviews", "subjects" },
                values: new object[] { 0m, 0, new List<string> { "Econometría", "Microeconomía", "Macroeconomía", "Finanzas" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3306"),
                columns: new[] { "rating", "reviews", "subjects" },
                values: new object[] { 0m, 0, new List<string> { "Biología Celular", "Genética", "Microbiología" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3307"),
                columns: new[] { "rating", "reviews", "subjects" },
                values: new object[] { 0m, 0, new List<string> { "Circuitos", "Electrónica", "Señales", "Control" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3308"),
                columns: new[] { "rating", "reviews", "subjects" },
                values: new object[] { 0m, 0, new List<string> { "Estadística", "Probabilidad", "R", "Análisis de Datos" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3309"),
                columns: new[] { "rating", "reviews", "subjects" },
                values: new object[] { 0m, 0, new List<string> { "Cálculo III", "Variable Compleja", "Topología" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3310"),
                columns: new[] { "rating", "reviews", "subjects" },
                values: new object[] { 0m, 0, new List<string> { "Inglés Académico", "TOEFL", "Redacción", "Español" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3311"),
                columns: new[] { "rating", "reviews", "subjects" },
                values: new object[] { 0m, 0, new List<string> { "Física Médica", "Radiología", "Protección Radiológica" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3312"),
                columns: new[] { "rating", "reviews", "subjects" },
                values: new object[] { 0m, 0, new List<string> { "Estática", "Resistencia", "Hormigón", "Diseño Estructural" } });

            migrationBuilder.CreateIndex(
                name: "ix_reviews_student_created",
                table: "reviews",
                columns: new[] { "student_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_reviews_tutor_created",
                table: "reviews",
                columns: new[] { "tutor_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ux_reviews_reservation_id",
                table: "reviews",
                column: "reservation_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "reviews");

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3301"),
                columns: new[] { "rating", "reviews", "subjects" },
                values: new object[] { 4.98m, 184, new List<string> { "Cálculo I", "Cálculo II", "Álgebra Lineal", "EDOs" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3302"),
                columns: new[] { "rating", "reviews", "subjects" },
                values: new object[] { 5.00m, 92, new List<string> { "Python", "Algoritmos", "Estructuras de Datos", "IA" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3303"),
                columns: new[] { "rating", "reviews", "subjects" },
                values: new object[] { 4.90m, 115, new List<string> { "Física I", "Física II", "Termodinámica", "Mecánica" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3304"),
                columns: new[] { "rating", "reviews", "subjects" },
                values: new object[] { 4.95m, 140, new List<string> { "Química Orgánica", "Bioquímica", "Farmacología" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3305"),
                columns: new[] { "rating", "reviews", "subjects" },
                values: new object[] { 4.85m, 78, new List<string> { "Econometría", "Microeconomía", "Macroeconomía", "Finanzas" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3306"),
                columns: new[] { "rating", "reviews", "subjects" },
                values: new object[] { 4.92m, 103, new List<string> { "Biología Celular", "Genética", "Microbiología" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3307"),
                columns: new[] { "rating", "reviews", "subjects" },
                values: new object[] { 4.78m, 56, new List<string> { "Circuitos", "Electrónica", "Señales", "Control" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3308"),
                columns: new[] { "rating", "reviews", "subjects" },
                values: new object[] { 4.88m, 67, new List<string> { "Estadística", "Probabilidad", "R", "Análisis de Datos" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3309"),
                columns: new[] { "rating", "reviews", "subjects" },
                values: new object[] { 4.97m, 201, new List<string> { "Cálculo III", "Variable Compleja", "Topología" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3310"),
                columns: new[] { "rating", "reviews", "subjects" },
                values: new object[] { 4.93m, 88, new List<string> { "Inglés Académico", "TOEFL", "Redacción", "Español" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3311"),
                columns: new[] { "rating", "reviews", "subjects" },
                values: new object[] { 4.81m, 44, new List<string> { "Física Médica", "Radiología", "Protección Radiológica" } });

            migrationBuilder.UpdateData(
                table: "tutors",
                keyColumn: "id",
                keyValue: new Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3312"),
                columns: new[] { "rating", "reviews", "subjects" },
                values: new object[] { 4.76m, 39, new List<string> { "Estática", "Resistencia", "Hormigón", "Diseño Estructural" } });
        }
    }
}

// ROLLBACK MANUAL — si `dotnet ef database update 20261202002134_AddExternalIdentityToUsers`
// no está disponible (BD ya migrada en otro entorno), ejecutar en PostgreSQL:
//
//   BEGIN;
//   DROP TABLE IF EXISTS reviews;
//   COMMIT;
//
// Esto deja `tutors.rating` y `tutors.reviews` en 0 (derivados de reseñas reales).
// Si hace falta restaurar el seed histórico del catálogo (valores ficticios previos):
//
//   UPDATE tutors SET rating = 4.98, reviews = 184 WHERE id = '3f2504e0-4f89-11d3-9a0c-0305e82c3301';
//   UPDATE tutors SET rating = 5.00, reviews =  92 WHERE id = '3f2504e0-4f89-11d3-9a0c-0305e82c3302';
//   UPDATE tutors SET rating = 4.90, reviews = 115 WHERE id = '3f2504e0-4f89-11d3-9a0c-0305e82c3303';
//   UPDATE tutors SET rating = 4.95, reviews = 140 WHERE id = '3f2504e0-4f89-11d3-9a0c-0305e82c3304';
//   UPDATE tutors SET rating = 4.85, reviews =  78 WHERE id = '3f2504e0-4f89-11d3-9a0c-0305e82c3305';
//   UPDATE tutors SET rating = 4.92, reviews = 103 WHERE id = '3f2504e0-4f89-11d3-9a0c-0305e82c3306';
//   UPDATE tutors SET rating = 4.78, reviews =  56 WHERE id = '3f2504e0-4f89-11d3-9a0c-0305e82c3307';
//   UPDATE tutors SET rating = 4.88, reviews =  67 WHERE id = '3f2504e0-4f89-11d3-9a0c-0305e82c3308';
//   UPDATE tutors SET rating = 4.97, reviews = 201 WHERE id = '3f2504e0-4f89-11d3-9a0c-0305e82c3309';
//   UPDATE tutors SET rating = 4.93, reviews =  88 WHERE id = '3f2504e0-4f89-11d3-9a0c-0305e82c3310';
//   UPDATE tutors SET rating = 4.81, reviews =  44 WHERE id = '3f2504e0-4f89-11d3-9a0c-0305e82c3311';
//   UPDATE tutors SET rating = 4.76, reviews =  39 WHERE id = '3f2504e0-4f89-11d3-9a0c-0305e82c3312';
