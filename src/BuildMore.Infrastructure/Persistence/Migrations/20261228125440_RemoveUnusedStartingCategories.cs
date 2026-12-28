using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BuildMore.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveUnusedStartingCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "DELETE FROM expense_categories c WHERE c.key IS NOT NULL AND NOT EXISTS (SELECT 1 FROM expenses e WHERE e.category_id = c.id);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
