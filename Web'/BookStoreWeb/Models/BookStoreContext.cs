using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace BookStoreWeb.Models;

public partial class BookStoreContext : DbContext
{
    public BookStoreContext()
    {
    }

    public BookStoreContext(DbContextOptions<BookStoreContext> options)
        : base(options)
    {
    }
    // xóa cái user

    public virtual DbSet<Book> Books { get; set; }

    public virtual DbSet<BookSale> BookSales { get; set; }

    public virtual DbSet<Cart> Carts { get; set; }

    public virtual DbSet<CartItem> CartItems { get; set; }

    public virtual DbSet<Category> Categories { get; set; }

    public virtual DbSet<Discount> Discounts { get; set; }

    public virtual DbSet<Order> Orders { get; set; }

    public virtual DbSet<Revenue> Revenues { get; set; }

    public virtual DbSet<ShipmentMethod> ShipmentMethods { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseSqlServer("server=localhost;user Id=sa;password=248651379;database=BookStore;TrustServerCertificate=true");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.UseCollation("SQL_Latin1_General_CP1_CI_AS");

        modelBuilder.Entity<Book>(entity =>
        {
            entity.HasKey(e => e.BookId).HasName("pk_Store_Book");

            entity.ToTable("Book", "Store", tb => tb.HasTrigger("tr_InitBookSales"));

            entity.Property(e => e.BookId).HasColumnName("BookID");
            entity.Property(e => e.AltText).HasMaxLength(100);
            entity.Property(e => e.Author).HasMaxLength(50);
            entity.Property(e => e.BookCover).HasMaxLength(255);
            entity.Property(e => e.BookDesc).HasMaxLength(200);
            entity.Property(e => e.BookName).HasMaxLength(100);
            entity.Property(e => e.CategoryId).HasColumnName("CategoryID");
            entity.Property(e => e.DiscountId).HasColumnName("DiscountID");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Publisher).HasMaxLength(50);
            entity.Property(e => e.Stock).HasDefaultValue(0);
            entity.Property(e => e.Translator).HasMaxLength(50);
            entity.Property(e => e.UnitPrice).HasColumnType("decimal(10, 2)");

            entity.HasOne(d => d.Category).WithMany(p => p.Books)
                .HasForeignKey(d => d.CategoryId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_Store_CategoryID");

            entity.HasOne(d => d.Discount).WithMany(p => p.Books)
                .HasForeignKey(d => d.DiscountId)
                .HasConstraintName("fk_Store_DiscountID");
        });

        modelBuilder.Entity<BookSale>(entity =>
        {
            entity.HasKey(e => e.BookSalesId).HasName("pk_Report_BookSales");

            entity.ToTable("BookSales", "Report");

            entity.HasIndex(e => e.BookId, "uq_Report_Book").IsUnique();

            entity.Property(e => e.BookSalesId).HasColumnName("BookSalesID");
            entity.Property(e => e.BookId).HasColumnName("BookID");
            entity.Property(e => e.QuantitySold).HasDefaultValue(0);
            entity.Property(e => e.TotalRevenue)
                .HasDefaultValue(0m)
                .HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Book).WithOne(p => p.BookSale)
                .HasForeignKey<BookSale>(d => d.BookId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_Report_Book");
        });

        modelBuilder.Entity<Cart>(entity =>
        {
            entity.HasKey(e => e.CartId).HasName("PK__Cart__51BCD79796F68125");

            entity.ToTable("Cart", "OrderSystem");

            entity.Property(e => e.CartId).HasColumnName("CartID");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.TotalPrice).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.AspNetUserId).HasColumnName("AspNetUserId"); // đổi thành cái này

            entity.HasOne(d => d.AspNetUser).WithMany(p => p.Carts)
                .HasForeignKey(d => d.AspNetUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_OrderSystem_Cart_AspNetUsers"); // tên fk trong db
        });

        modelBuilder.Entity<CartItem>(entity =>
        {
            entity.HasKey(e => e.CartItemId).HasName("pk_OderSystem_CartItemID");

            entity.ToTable("CartItem", "OrderSystem", tb =>
                {
                    tb.HasTrigger("tr_CartItem_Insert");
                    tb.HasTrigger("tr_CartItem_SyncPrice");
                    tb.HasTrigger("tr_UpdateCartTotal_OnCartItem");
                });

            entity.Property(e => e.CartItemId).HasColumnName("CartItemID");
            entity.Property(e => e.BookId).HasColumnName("BookID");
            entity.Property(e => e.CartId).HasColumnName("CartID");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.SubTotal)
                .HasComputedColumnSql("([Amount]*[UnitPrice])", true)
                .HasColumnType("decimal(21, 2)");
            entity.Property(e => e.UnitPrice).HasColumnType("decimal(10, 2)");

            entity.HasOne(d => d.Cart).WithMany(p => p.CartItems)
                .HasForeignKey(d => d.CartId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_OrderSystem_CartID");
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasKey(e => e.CategoryId).HasName("pk_Store_Category");

            entity.ToTable("Category", "Store");

            entity.Property(e => e.CategoryId).HasColumnName("CategoryID");
            entity.Property(e => e.CategoryName).HasMaxLength(100);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
        });

        modelBuilder.Entity<Discount>(entity =>
        {
            entity.HasKey(e => e.DiscountId).HasName("pk_Store_Discount");

            entity.ToTable("Discount", "Store");

            entity.Property(e => e.DiscountId).HasColumnName("DiscountID");
            entity.Property(e => e.DiscountName).HasMaxLength(100);
            entity.Property(e => e.DiscountPercentage).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(e => e.OrderId).HasName("pk_OrderSystem_Order");

            entity.ToTable("Order", "OrderSystem");

            entity.Property(e => e.OrderId).HasColumnName("OrderID");
            entity.Property(e => e.CartId).HasColumnName("CartID");
            entity.Property(e => e.ConfirmDate).HasColumnType("datetime");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.OrderStatus)
                .HasMaxLength(20)
                .HasDefaultValue("Pending");
            entity.Property(e => e.ShipmentMethodId).HasColumnName("ShipmentMethodID");

            entity.HasOne(d => d.Cart).WithMany(p => p.Orders)
                .HasForeignKey(d => d.CartId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_OrderSystem_CartID_Order");

            entity.HasOne(d => d.ShipmentMethod).WithMany(p => p.Orders)
                .HasForeignKey(d => d.ShipmentMethodId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_Shipment_ShipmentID");
        });

        modelBuilder.Entity<Revenue>(entity =>
        {
            entity.HasKey(e => e.RevenueId).HasName("pk_Report_Revenue");

            entity.ToTable("Revenue", "Report");

            entity.Property(e => e.RevenueId).HasColumnName("RevenueID");
            entity.Property(e => e.GeneratedDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.TotalBooksSold).HasDefaultValue(0);
            entity.Property(e => e.TotalRevenue)
                .HasDefaultValue(0m)
                .HasColumnType("decimal(10, 2)");
        });

        modelBuilder.Entity<ShipmentMethod>(entity =>
        {
            entity.HasKey(e => e.ShipmentMethodId).HasName("pk_Shipment_ShipmentMethod");

            entity.ToTable("ShipmentMethod", "Shipment");

            entity.Property(e => e.ShipmentMethodId).HasColumnName("ShipmentMethodID");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.MethodName).HasMaxLength(100);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
