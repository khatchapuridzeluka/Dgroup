using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SilverMoon.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddWhatsAppChats : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "whatsapp_number",
                table: "chat_conversations",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_chat_conversations_project_id_whatsapp_number_last_activity",
                table: "chat_conversations",
                columns: new[] { "project_id", "whatsapp_number", "last_activity_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_chat_conversations_project_id_whatsapp_number_last_activity",
                table: "chat_conversations");

            migrationBuilder.DropColumn(
                name: "whatsapp_number",
                table: "chat_conversations");
        }
    }
}
