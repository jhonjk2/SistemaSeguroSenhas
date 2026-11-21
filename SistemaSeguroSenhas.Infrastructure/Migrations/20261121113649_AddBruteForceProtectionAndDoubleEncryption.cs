using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaSeguroSenhas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddBruteForceProtectionAndDoubleEncryption : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FailedAttempts",
                table: "ShareTokens",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "PasswordSalt",
                table: "Secrets",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FailedAttempts",
                table: "ShareTokens");

            migrationBuilder.DropColumn(
                name: "PasswordSalt",
                table: "Secrets");
        }
    }
}
