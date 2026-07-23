using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BackendChallenge.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddStatusAndTypeCheckConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_StockTransactions_TransactionType",
                table: "StockTransactions",
                sql: "\"TransactionType\" IN ('IMPORT', 'EXPORT', 'ADJUSTMENT')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SalesOrders_PaymentStatus",
                table: "SalesOrders",
                sql: "\"PaymentStatus\" IN ('UNPAID', 'PARTIAL', 'PAID')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SalesOrders_Status",
                table: "SalesOrders",
                sql: "\"Status\" IN ('DRAFT', 'CONFIRMED', 'CANCELLED')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PurchaseOrders_Status",
                table: "PurchaseOrders",
                sql: "\"Status\" IN ('DRAFT', 'CONFIRMED', 'CANCELLED')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Payments_PaymentMethod",
                table: "Payments",
                sql: "\"PaymentMethod\" IN ('CASH', 'BANK_TRANSFER', 'CARD')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_StockTransactions_TransactionType",
                table: "StockTransactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SalesOrders_PaymentStatus",
                table: "SalesOrders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SalesOrders_Status",
                table: "SalesOrders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PurchaseOrders_Status",
                table: "PurchaseOrders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Payments_PaymentMethod",
                table: "Payments");
        }
    }
}
