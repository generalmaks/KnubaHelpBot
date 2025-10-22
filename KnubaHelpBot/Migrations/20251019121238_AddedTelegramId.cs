using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KnubaHelpBot.Migrations
{
    /// <inheritdoc />
    public partial class AddedTelegramId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "TelegramId",
                table: "HelpForms",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TelegramId",
                table: "HelpForms");
        }
    }
}
