using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RailwaysProject.Migrations
{
    /// <inheritdoc />
    public partial class refundmigration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsRefunded",
                table: "Reservations",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "RefundDate",
                table: "Reservations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Deduction",
                table: "PaymentTransactions",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "RefundAmount",
                table: "PaymentTransactions",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "TransactionType",
                table: "PaymentTransactions",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsRefunded",
                table: "Reservations");

            migrationBuilder.DropColumn(
                name: "RefundDate",
                table: "Reservations");

            migrationBuilder.DropColumn(
                name: "Deduction",
                table: "PaymentTransactions");

            migrationBuilder.DropColumn(
                name: "RefundAmount",
                table: "PaymentTransactions");

            migrationBuilder.DropColumn(
                name: "TransactionType",
                table: "PaymentTransactions");
        }
    }
}
