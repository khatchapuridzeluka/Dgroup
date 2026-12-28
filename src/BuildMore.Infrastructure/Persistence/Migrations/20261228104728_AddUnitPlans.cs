using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BuildMore.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUnitPlans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "plan_at",
                table: "units",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "unit_plans",
                columns: table => new
                {
                    unit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    original = table.Column<byte[]>(type: "bytea", nullable: false),
                    original_type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    preview = table.Column<byte[]>(type: "bytea", nullable: false),
                    preview_type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    width = table.Column<int>(type: "integer", nullable: false),
                    height = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_unit_plans", x => x.unit_id);
                    table.ForeignKey(
                        name: "fk_unit_plans_units_unit_id",
                        column: x => x.unit_id,
                        principalTable: "units",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "unit_plans");

            migrationBuilder.DropColumn(
                name: "plan_at",
                table: "units");
        }
    }
}
