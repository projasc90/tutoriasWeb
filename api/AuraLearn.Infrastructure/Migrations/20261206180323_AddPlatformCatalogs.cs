using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuraLearn.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPlatformCatalogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "platform_catalogs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    content = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_platform_catalogs", x => x.id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "platform_catalogs");
        }

        // ROLLBACK MANUAL (ejecutar fuera de EF si la migración ya se aplicó en
        // producción y se necesita revertir tabla + datos):
        //
        //   DROP TABLE IF EXISTS platform_catalogs;
        //
        // La tabla es un singleton sin FKs entrantes, así que el rollback es
        // seguro: los clientes caen a los defaults del código
        // (CatalogsJson.Defaults) mientras la fila no exista.
    }
}
