using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalgadosTrigo.Api.Migrations
{
    /// <inheritdoc />
    public partial class OrderDates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "RequestedDeliveryDate",
                table: "orders",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "ScheduledProductionDate",
                table: "orders",
                type: "date",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RequestedDeliveryDate",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "ScheduledProductionDate",
                table: "orders");
        }
    }
}
