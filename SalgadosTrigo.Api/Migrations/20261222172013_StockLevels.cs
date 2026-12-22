using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalgadosTrigo.Api.Migrations
{
    /// <inheritdoc />
    public partial class StockLevels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "AverageCost",
                table: "stock_balances",
                type: "numeric(14,2)",
                precision: 14,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MinimumQuantity",
                table: "products",
                type: "numeric(14,3)",
                precision: 14,
                scale: 3,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AverageCost",
                table: "stock_balances");

            migrationBuilder.DropColumn(
                name: "MinimumQuantity",
                table: "products");
        }
    }
}
