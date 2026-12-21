
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WMS_Warehouse_Management_System.Model;

namespace WMS_Warehouse_Management_System.EF
{
    public class AppDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, string>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        // WMS Tables

        public DbSet<Category> Categories { get; set; } = null!;

        public DbSet<Product> Products { get; set; } = null!;

        public DbSet<Supplier> Suppliers { get; set; } = null!;

        public DbSet<Stock> Stocks { get; set; } = null!;

        public DbSet<GoodsReceipt> GoodsReceipts { get; set; } = null!;

        public DbSet<GoodsReceiptItem> GoodsReceiptItems { get; set; } = null!;

        public DbSet<GoodsDispatch> GoodsDispatches { get; set; } = null!;

        public DbSet<GoodsDispatchItem> GoodsDispatchItems { get; set; } = null!;

        public DbSet<StockMovement> StockMovements { get; set; } = null!;


        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // =====================================
            // 1. PRIMARY KEY CONFIGURATION
            // =====================================

            builder.Entity<Category>()
                .HasKey(c => c.CategoryId);

            builder.Entity<Product>()
                .HasKey(p => p.ProductId);

            builder.Entity<Supplier>()
                .HasKey(s => s.SupplierId);

            builder.Entity<Stock>()
                .HasKey(s => s.StockId);

            builder.Entity<GoodsReceipt>()
                .HasKey(r => r.ReceiptId);

            builder.Entity<GoodsReceiptItem>()
                .HasKey(i => i.ReceiptItemId);

            builder.Entity<GoodsDispatch>()
                .HasKey(d => d.DispatchId);

            builder.Entity<GoodsDispatchItem>()
                .HasKey(i => i.DispatchItemId);

            builder.Entity<StockMovement>()
                .HasKey(m => m.StockMovementId);


            // =====================================
            // 2. PRODUCT - CATEGORY
            // One Category has Many Products
            // =====================================

            builder.Entity<Product>()
                .HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);


            // =====================================
            // 3. PRODUCT - STOCK
            // One-to-One Relationship
            // =====================================

            builder.Entity<Stock>()
                .HasOne(s => s.Product)
                .WithOne()
                .HasForeignKey<Stock>(s => s.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Stock>()
                .HasIndex(s => s.ProductId)
                .IsUnique();


            // =====================================
            // 4. SUPPLIER - GOODS RECEIPT
            // One Supplier has Many Receipts
            // =====================================

            builder.Entity<GoodsReceipt>()
                .HasOne(r => r.Supplier)
                .WithMany()
                .HasForeignKey(r => r.SupplierId)
                .OnDelete(DeleteBehavior.Restrict);


            // =====================================
            // 5. GOODS RECEIPT - RECEIPT ITEMS
            // One Receipt has Many Items
            // =====================================

            builder.Entity<GoodsReceiptItem>()
                .HasOne(i => i.GoodsReceipt)
                .WithMany(r => r.Items)
                .HasForeignKey(i => i.ReceiptId)
                .OnDelete(DeleteBehavior.Cascade);


            // =====================================
            // 6. PRODUCT - GOODS RECEIPT ITEMS
            // One Product has Many Receipt Items
            // =====================================

            builder.Entity<GoodsReceiptItem>()
                .HasOne(i => i.Product)
                .WithMany()
                .HasForeignKey(i => i.ProductId)
                .OnDelete(DeleteBehavior.Restrict);


            // =====================================
            // 7. GOODS DISPATCH - DISPATCH ITEMS
            // One Dispatch has Many Items
            // =====================================

            builder.Entity<GoodsDispatchItem>()
                .HasOne(i => i.GoodsDispatch)
                .WithMany(d => d.Items)
                .HasForeignKey(i => i.DispatchId)
                .OnDelete(DeleteBehavior.Cascade);


            // =====================================
            // 8. PRODUCT - GOODS DISPATCH ITEMS
            // One Product has Many Dispatch Items
            // =====================================

            builder.Entity<GoodsDispatchItem>()
                .HasOne(i => i.Product)
                .WithMany()
                .HasForeignKey(i => i.ProductId)
                .OnDelete(DeleteBehavior.Restrict);


            // =====================================
            // 9. PRODUCT - STOCK MOVEMENTS
            // One Product has Many Movements
            // =====================================

            builder.Entity<StockMovement>()
                .HasOne(m => m.Product)
                .WithMany()
                .HasForeignKey(m => m.ProductId)
                .OnDelete(DeleteBehavior.Restrict);


            // =====================================
            // 10. UNIQUE CONSTRAINTS
            // =====================================

            builder.Entity<Category>()
                .HasIndex(c => c.CategoryName)
                .IsUnique();

            builder.Entity<Product>()
                .HasIndex(p => p.SKU)
                .IsUnique();

            builder.Entity<GoodsReceipt>()
                .HasIndex(r => r.ReceiptNumber)
                .IsUnique();

            builder.Entity<GoodsDispatch>()
                .HasIndex(d => d.DispatchNumber)
                .IsUnique();


            // =====================================
            // 11. CHECK CONSTRAINTS
            // =====================================

            builder.Entity<Stock>()
                .ToTable(t => t.HasCheckConstraint(
                    "CK_Stocks_Quantity",
                    "Quantity >= 0"));

            builder.Entity<Product>()
                .ToTable(t => t.HasCheckConstraint(
                    "CK_Products_MinimumStockLevel",
                    "MinimumStockLevel >= 0"));

            builder.Entity<GoodsReceiptItem>()
                .ToTable(t => t.HasCheckConstraint(
                    "CK_GoodsReceiptItems_Quantity",
                    "Quantity > 0"));

            builder.Entity<GoodsDispatchItem>()
                .ToTable(t => t.HasCheckConstraint(
                    "CK_GoodsDispatchItems_Quantity",
                    "Quantity > 0"));

            builder.Entity<StockMovement>()
                .ToTable(t => t.HasCheckConstraint(
                    "CK_StockMovements_Quantity",
                    "Quantity > 0"));
        }
    }
}
