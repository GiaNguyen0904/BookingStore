using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BookStoreWeb.Migrations
{
    /// <inheritdoc />
    public partial class init : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "Store");

            migrationBuilder.EnsureSchema(
                name: "Report");

            migrationBuilder.EnsureSchema(
                name: "OrderSystem");

            migrationBuilder.EnsureSchema(
                name: "Shipment");

            migrationBuilder.EnsureSchema(
                name: "Account");

            migrationBuilder.CreateTable(
                name: "Category",
                schema: "Store",
                columns: table => new
                {
                    CategoryID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CategoryName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_Store_Category", x => x.CategoryID);
                });

            migrationBuilder.CreateTable(
                name: "Discount",
                schema: "Store",
                columns: table => new
                {
                    DiscountID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DiscountName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DiscountPercentage = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_Store_Discount", x => x.DiscountID);
                });

            migrationBuilder.CreateTable(
                name: "Revenue",
                schema: "Report",
                columns: table => new
                {
                    RevenueID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TotalRevenue = table.Column<decimal>(type: "decimal(10,2)", nullable: true, defaultValue: 0m),
                    TotalBooksSold = table.Column<int>(type: "int", nullable: true, defaultValue: 0),
                    GeneratedDate = table.Column<DateTime>(type: "datetime", nullable: true, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_Report_Revenue", x => x.RevenueID);
                });

            migrationBuilder.CreateTable(
                name: "ShipmentMethod",
                schema: "Shipment",
                columns: table => new
                {
                    ShipmentMethodID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MethodName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_Shipment_ShipmentMethod", x => x.ShipmentMethodID);
                });

            migrationBuilder.CreateTable(
                name: "User",
                schema: "Account",
                columns: table => new
                {
                    UserID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FirstName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    LastName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    UserAddress = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_Account_User", x => x.UserID);
                });

            migrationBuilder.CreateTable(
                name: "Book",
                schema: "Store",
                columns: table => new
                {
                    BookID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BookName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    BookDesc = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CategoryID = table.Column<int>(type: "int", nullable: false),
                    Author = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Translator = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Publisher = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PublishDate = table.Column<DateOnly>(type: "date", nullable: false),
                    BookCover = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    AltText = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Pages = table.Column<int>(type: "int", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    DiscountID = table.Column<int>(type: "int", nullable: true),
                    Stock = table.Column<int>(type: "int", nullable: true, defaultValue: 0),
                    ReorderQuantity = table.Column<int>(type: "int", nullable: false),
                    ReorderLevel = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_Store_Book", x => x.BookID);
                    table.ForeignKey(
                        name: "fk_Store_CategoryID",
                        column: x => x.CategoryID,
                        principalSchema: "Store",
                        principalTable: "Category",
                        principalColumn: "CategoryID");
                    table.ForeignKey(
                        name: "fk_Store_DiscountID",
                        column: x => x.DiscountID,
                        principalSchema: "Store",
                        principalTable: "Discount",
                        principalColumn: "DiscountID");
                });

            migrationBuilder.CreateTable(
                name: "Cart",
                schema: "OrderSystem",
                columns: table => new
                {
                    CartID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    UserID = table.Column<int>(type: "int", nullable: false),
                    CartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    TotalPrice = table.Column<decimal>(type: "decimal(10,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Cart__51BCD79796F68125", x => x.CartID);
                    table.ForeignKey(
                        name: "fk_Account_User",
                        column: x => x.UserID,
                        principalSchema: "Account",
                        principalTable: "User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "BookSales",
                schema: "Report",
                columns: table => new
                {
                    BookSalesID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BookID = table.Column<int>(type: "int", nullable: false),
                    QuantitySold = table.Column<int>(type: "int", nullable: true, defaultValue: 0),
                    TotalRevenue = table.Column<decimal>(type: "decimal(18,2)", nullable: true, defaultValue: 0m)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_Report_BookSales", x => x.BookSalesID);
                    table.ForeignKey(
                        name: "fk_Report_Book",
                        column: x => x.BookID,
                        principalSchema: "Store",
                        principalTable: "Book",
                        principalColumn: "BookID");
                });

            migrationBuilder.CreateTable(
                name: "CartItem",
                schema: "OrderSystem",
                columns: table => new
                {
                    CartItemID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CartID = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<int>(type: "int", nullable: false),
                    BookID = table.Column<int>(type: "int", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    SubTotal = table.Column<decimal>(type: "decimal(21,2)", nullable: false, computedColumnSql: "([Amount]*[UnitPrice])", stored: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_OderSystem_CartItemID", x => x.CartItemID);
                    table.ForeignKey(
                        name: "fk_OrderSystem_CartID",
                        column: x => x.CartID,
                        principalSchema: "OrderSystem",
                        principalTable: "Cart",
                        principalColumn: "CartID");
                });

            migrationBuilder.CreateTable(
                name: "Order",
                schema: "OrderSystem",
                columns: table => new
                {
                    OrderID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CartID = table.Column<int>(type: "int", nullable: false),
                    ShipmentMethodID = table.Column<int>(type: "int", nullable: false),
                    OrderDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ConfirmDate = table.Column<DateTime>(type: "datetime", nullable: true),
                    OrderStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true, defaultValue: "Pending"),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_OrderSystem_Order", x => x.OrderID);
                    table.ForeignKey(
                        name: "fk_OrderSystem_CartID_Order",
                        column: x => x.CartID,
                        principalSchema: "OrderSystem",
                        principalTable: "Cart",
                        principalColumn: "CartID");
                    table.ForeignKey(
                        name: "fk_Shipment_ShipmentID",
                        column: x => x.ShipmentMethodID,
                        principalSchema: "Shipment",
                        principalTable: "ShipmentMethod",
                        principalColumn: "ShipmentMethodID");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Book_CategoryID",
                schema: "Store",
                table: "Book",
                column: "CategoryID");

            migrationBuilder.CreateIndex(
                name: "IX_Book_DiscountID",
                schema: "Store",
                table: "Book",
                column: "DiscountID");

            migrationBuilder.CreateIndex(
                name: "uq_Report_Book",
                schema: "Report",
                table: "BookSales",
                column: "BookID",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Cart_UserID",
                schema: "OrderSystem",
                table: "Cart",
                column: "UserID");

            migrationBuilder.CreateIndex(
                name: "IX_CartItem_CartID",
                schema: "OrderSystem",
                table: "CartItem",
                column: "CartID");

            migrationBuilder.CreateIndex(
                name: "IX_Order_CartID",
                schema: "OrderSystem",
                table: "Order",
                column: "CartID");

            migrationBuilder.CreateIndex(
                name: "IX_Order_ShipmentMethodID",
                schema: "OrderSystem",
                table: "Order",
                column: "ShipmentMethodID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BookSales",
                schema: "Report");

            migrationBuilder.DropTable(
                name: "CartItem",
                schema: "OrderSystem");

            migrationBuilder.DropTable(
                name: "Order",
                schema: "OrderSystem");

            migrationBuilder.DropTable(
                name: "Revenue",
                schema: "Report");

            migrationBuilder.DropTable(
                name: "Book",
                schema: "Store");

            migrationBuilder.DropTable(
                name: "Cart",
                schema: "OrderSystem");

            migrationBuilder.DropTable(
                name: "ShipmentMethod",
                schema: "Shipment");

            migrationBuilder.DropTable(
                name: "Category",
                schema: "Store");

            migrationBuilder.DropTable(
                name: "Discount",
                schema: "Store");

            migrationBuilder.DropTable(
                name: "User",
                schema: "Account");
        }
    }
}
