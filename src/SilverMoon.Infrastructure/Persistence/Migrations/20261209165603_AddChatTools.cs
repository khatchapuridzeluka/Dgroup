using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SilverMoon.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddChatTools : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "links",
                table: "chat_messages",
                type: "jsonb",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "tools",
                table: "chat_messages",
                type: "jsonb",
                nullable: false,
                defaultValue: "[]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "links",
                table: "chat_messages");

            migrationBuilder.DropColumn(
                name: "tools",
                table: "chat_messages");
        }
    }
}
