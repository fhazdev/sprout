using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sprout.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class HasQuantities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "has_quantities",
                table: "list_types",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // Accounts made before this get what new ones start with. See StarterTypes.
            migrationBuilder.Sql("UPDATE list_types SET has_quantities = TRUE WHERE name = 'Grocery list'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "has_quantities",
                table: "list_types");
        }
    }
}
