using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChocolateWarehouse.Migrations
{
    /// <inheritdoc />
    public partial class MoveMinimumQuantityToStoreInventory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Products_MinimumQuantity",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "MinimumQuantity",
                table: "Products");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MinimumQuantity",
                table: "Products",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Products_MinimumQuantity",
                table: "Products",
                sql: "\"MinimumQuantity\" >= 0");
        }
    }
}
