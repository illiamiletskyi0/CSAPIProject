using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPetPatientDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "attributes",
                table: "pet_patients",
                type: "jsonb",
                nullable: false,
                defaultValue: "{\"breed\":null,\"weight_kg\":null,\"allergies\":null}");

            migrationBuilder.AddColumn<string>(
                name: "description",
                table: "pet_patients",
                type: "varchar(500)",
                nullable: false,
                defaultValue: "No description");

            migrationBuilder.AddColumn<DateTime>(
                name: "updated_at",
                table: "pet_patients",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "attributes",
                table: "pet_patients");

            migrationBuilder.DropColumn(
                name: "description",
                table: "pet_patients");

            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "pet_patients");
        }
    }
}
