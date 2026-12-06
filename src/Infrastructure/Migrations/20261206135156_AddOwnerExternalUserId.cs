using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddOwnerExternalUserId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "external_user_id",
                table: "owners",
                type: "varchar(255)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_owners_email",
                table: "owners",
                column: "email",
                unique: true,
                filter: "\"email\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_owners_external_user_id",
                table: "owners",
                column: "external_user_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_owners_email",
                table: "owners");

            migrationBuilder.DropIndex(
                name: "ix_owners_external_user_id",
                table: "owners");

            migrationBuilder.DropColumn(
                name: "external_user_id",
                table: "owners");
        }
    }
}
