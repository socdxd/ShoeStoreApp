using Microsoft.EntityFrameworkCore;
using ShoeStoreApp.Models;

namespace ShoeStoreApp.Data
{
    public class ShoeStoreDbContext : DbContext
    {
        public DbSet<Product> Products { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<PickupPoint> PickupPoints { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseSqlServer(
                    @"Data Source=.\SQLEXPRESS;Initial Catalog=DBShoeStoreDB;Integrated Security=True;TrustServerCertificate=True;MultipleActiveResultSets=True;");
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Product>(entity =>
            {
                entity.ToTable("Product");
                entity.HasKey(e => e.ArticleNumber);
                entity.Property(e => e.Cost).HasPrecision(18, 2);
            });

            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("User");
                entity.HasKey(e => e.UserID);
                entity.HasIndex(e => e.UserLogin).IsUnique();
            });

            modelBuilder.Entity<Order>(entity =>
            {
                entity.ToTable("Order");
                entity.HasKey(e => e.OrderID);

                entity.HasOne(e => e.Product)
                    .WithMany()
                    .HasForeignKey(e => e.OrderArticleNumber)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.PickupPoint)
                    .WithMany(p => p.Orders)
                    .HasForeignKey(e => e.OrderPickupPoint)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Client)
                    .WithMany(u => u.Orders)
                    .HasForeignKey(e => e.OrderClientID)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<PickupPoint>(entity =>
            {
                entity.ToTable("PickupPoint");
                entity.HasKey(e => e.PickupPointID);
            });
        }
    }
}
