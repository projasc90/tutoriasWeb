using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuraLearn.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddReservationSubjectAndProof : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "comprobante_content_type",
                table: "reservations",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "comprobante_file_name",
                table: "reservations",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "comprobante_size_bytes",
                table: "reservations",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "comprobante_storage_path",
                table: "reservations",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "subject",
                table: "reservations",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);












        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "comprobante_content_type",
                table: "reservations");

            migrationBuilder.DropColumn(
                name: "comprobante_file_name",
                table: "reservations");

            migrationBuilder.DropColumn(
                name: "comprobante_size_bytes",
                table: "reservations");

            migrationBuilder.DropColumn(
                name: "comprobante_storage_path",
                table: "reservations");

            migrationBuilder.DropColumn(
                name: "subject",
                table: "reservations");












        }
    }
}
