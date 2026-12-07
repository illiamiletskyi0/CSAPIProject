using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RenamePetPatientToPet : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(
                name: "pet_patients",
                newName: "pets");

            migrationBuilder.RenameIndex(
                name: "ix_pet_patients_microchip_id",
                table: "pets",
                newName: "ix_pets_microchip_id");

            migrationBuilder.Sql(
                "ALTER TABLE pets RENAME CONSTRAINT pk_pet_patients TO pk_pets;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "ALTER TABLE pets RENAME CONSTRAINT pk_pets TO pk_pet_patients;");

            migrationBuilder.RenameIndex(
                name: "ix_pets_microchip_id",
                table: "pets",
                newName: "ix_pet_patients_microchip_id");

            migrationBuilder.RenameTable(
                name: "pets",
                newName: "pet_patients");
        }
    }
}
