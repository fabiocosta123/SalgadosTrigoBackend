using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalgadosTrigo.Api.Migrations
{
    /// <inheritdoc />
    public partial class ReportIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_stock_movements_ProductId",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "IX_receivables_CustomerId",
                table: "receivables");

            migrationBuilder.DropIndex(
                name: "IX_orders_CustomerId",
                table: "orders");

            migrationBuilder.DropIndex(
                name: "IX_orders_SellerId",
                table: "orders");

            migrationBuilder.CreateIndex(
                name: "IX_stock_movements_ProductId_CreatedAt",
                table: "stock_movements",
                columns: new[] { "ProductId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_receivables_CustomerId_Status_DueDate",
                table: "receivables",
                columns: new[] { "CustomerId", "Status", "DueDate" });

            migrationBuilder.CreateIndex(
                name: "IX_orders_CustomerId_OrderedAt",
                table: "orders",
                columns: new[] { "CustomerId", "OrderedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_orders_SellerId_OrderedAt",
                table: "orders",
                columns: new[] { "SellerId", "OrderedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_orders_Status_OrderedAt",
                table: "orders",
                columns: new[] { "Status", "OrderedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_customers_Segment_City",
                table: "customers",
                columns: new[] { "Segment", "City" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_stock_movements_ProductId_CreatedAt",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "IX_receivables_CustomerId_Status_DueDate",
                table: "receivables");

            migrationBuilder.DropIndex(
                name: "IX_orders_CustomerId_OrderedAt",
                table: "orders");

            migrationBuilder.DropIndex(
                name: "IX_orders_SellerId_OrderedAt",
                table: "orders");

            migrationBuilder.DropIndex(
                name: "IX_orders_Status_OrderedAt",
                table: "orders");

            migrationBuilder.DropIndex(
                name: "IX_customers_Segment_City",
                table: "customers");

            migrationBuilder.CreateIndex(
                name: "IX_stock_movements_ProductId",
                table: "stock_movements",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_receivables_CustomerId",
                table: "receivables",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_orders_CustomerId",
                table: "orders",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_orders_SellerId",
                table: "orders",
                column: "SellerId");
        }
    }
}
