using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPetTitle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("CREATE SEQUENCE pet_title_seq;");

            migrationBuilder.AddColumn<string>(
                name: "title",
                table: "pets",
                type: "varchar(255)",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE pets
                SET title = 'PET-' || to_char(now(), 'YYYY') || '-' || lpad(nextval('pet_title_seq')::text, 6, '0')
                WHERE title IS NULL;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "title",
                table: "pets",
                type: "varchar(255)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(255)",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_pets_title",
                table: "pets",
                column: "title",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_pets_title",
                table: "pets");

            migrationBuilder.DropColumn(
                name: "title",
                table: "pets");

            migrationBuilder.Sql("DROP SEQUENCE IF EXISTS pet_title_seq;");
        }
    }
}
