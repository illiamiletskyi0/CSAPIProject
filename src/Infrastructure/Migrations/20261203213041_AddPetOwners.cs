using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPetOwners : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "owners",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    full_name = table.Column<string>(type: "varchar(255)", nullable: false),
                    phone = table.Column<string>(type: "varchar(50)", nullable: false),
                    email = table.Column<string>(type: "varchar(255)", nullable: true),
                    address = table.Column<string>(type: "varchar(500)", nullable: true),
                    notes = table.Column<string>(type: "varchar(2000)", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "timezone('utc', now())"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_owners", x => x.id);
                });

            migrationBuilder.AddColumn<Guid>(
                name: "owner_id",
                table: "pets",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql(
                """
                INSERT INTO owners (id, full_name, phone, created_at)
                VALUES ('00000000-0000-0000-0000-000000000001', 'Unknown Owner', '0000000000', timezone('utc', now()));
                """);

            migrationBuilder.Sql(
                """
                UPDATE pets
                SET owner_id = '00000000-0000-0000-0000-000000000001'
                WHERE owner_id IS NULL;
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "owner_id",
                table: "pets",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_pets_owner_id",
                table: "pets",
                column: "owner_id");

            migrationBuilder.CreateIndex(
                name: "ix_owners_phone",
                table: "owners",
                column: "phone");

            migrationBuilder.AddForeignKey(
                name: "fk_pets_owners_owner_id",
                table: "pets",
                column: "owner_id",
                principalTable: "owners",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_pets_owners_owner_id",
                table: "pets");

            migrationBuilder.DropIndex(
                name: "ix_pets_owner_id",
                table: "pets");

            migrationBuilder.DropColumn(
                name: "owner_id",
                table: "pets");

            migrationBuilder.DropTable(
                name: "owners");
        }
    }
}
