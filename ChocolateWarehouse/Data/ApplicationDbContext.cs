using Microsoft.EntityFrameworkCore;
using ChocolateWarehouse.Models;

namespace ChocolateWarehouse.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Product> Products => Set<Product>();

        public DbSet<Store> Stores => Set<Store>();

        public DbSet<Order> Orders => Set<Order>();

        public DbSet<OrderItem> OrderItems => Set<OrderItem>();

        public DbSet<StockMovement> StockMovements
            => Set<StockMovement>();

        public DbSet<UserAccount> UserAccounts => Set<UserAccount>();

        public DbSet<StoreInventory> StoreInventories => Set<StoreInventory>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // PRODUCTS
            modelBuilder.Entity<Product>(entity =>
            {
                entity.HasIndex(p => p.SKU)
                    .IsUnique();

                entity.Property(p => p.Name)
                    .IsRequired()
                    .HasMaxLength(120);

                entity.Property(p => p.SKU)
                    .IsRequired()
                    .HasMaxLength(40);

                entity.ToTable(table =>
                {
                    table.HasCheckConstraint(
                        "CK_Products_Quantity",
                        "\"Quantity\" >= 0");
                });
            });

            // STORES
            modelBuilder.Entity<Store>(entity =>
            {
                entity.Property(s => s.Name)
                    .IsRequired()
                    .HasMaxLength(120);
            });

            // ORDERS
            modelBuilder.Entity<Order>(entity =>
            {
                entity.Property(o => o.Status)
                    .HasConversion<string>();

                entity.HasOne(o => o.Store)
                    .WithMany(s => s.Orders)
                    .HasForeignKey(o => o.StoreId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ORDER ITEMS
            modelBuilder.Entity<OrderItem>(entity =>
            {
                entity.HasIndex(i => new
                {
                    i.OrderId,
                    i.ProductId
                }).IsUnique();

                entity.HasOne(i => i.Order)
                    .WithMany(o => o.Items)
                    .HasForeignKey(i => i.OrderId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(i => i.Product)
                    .WithMany(p => p.OrderItems)
                    .HasForeignKey(i => i.ProductId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // STOCK MOVEMENTS
            modelBuilder.Entity<StockMovement>(entity =>
            {
                entity.Property(m => m.MovementType)
                    .HasConversion<string>();

                entity.Property(m => m.PerformedBy)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.HasOne(m => m.Product)
                    .WithMany(p => p.StockMovements)
                    .HasForeignKey(m => m.ProductId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(m => m.Order)
                    .WithMany(o => o.StockMovements)
                    .HasForeignKey(m => m.OrderId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // USER ACCOUNTS
            modelBuilder.Entity<UserAccount>(entity =>
            {
                entity.HasIndex(a => a.Username)
                    .IsUnique();

                entity.Property(a => a.Username)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(a => a.PasswordHash)
                    .IsRequired();

                entity.Property(a => a.Role)
                    .HasConversion<string>();

                entity.HasIndex(a => a.StoreId)
                    .IsUnique();

                entity.HasOne(a => a.Store)
                    .WithOne(s => s.Account)
                    .HasForeignKey<UserAccount>(a => a.StoreId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // STORE INVENTORIES
            modelBuilder.Entity<StoreInventory>(entity =>
            {
                entity.HasIndex(i => new
                {
                    i.StoreId,
                    i.ProductId
                }).IsUnique();

                entity.HasOne(i => i.Store)
                    .WithMany(s => s.Inventories)
                    .HasForeignKey(i => i.StoreId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(i => i.Product)
                    .WithMany(p => p.StoreInventories)
                    .HasForeignKey(i => i.ProductId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(table =>
                {
                    table.HasCheckConstraint(
                        "CK_StoreInventory_Quantity",
                        "\"Quantity\" >= 0");

                    table.HasCheckConstraint(
                        "CK_StoreInventory_MinimumQuantity",
                        "\"MinimumQuantity\" >= 0");
                });
            });
        }
    }
}