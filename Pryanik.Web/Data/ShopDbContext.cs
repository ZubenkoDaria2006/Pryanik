using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Pryanik.Web.Models;

namespace Pryanik.Web.Data;

public class ShopDbContext(DbContextOptions<ShopDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<CustomToy> CustomToys => Set<CustomToy>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<DeliveryDetails> DeliveryDetails => Set<DeliveryDetails>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<ApplicationUser>().Property(x => x.FirstName).HasMaxLength(80);
        b.Entity<Category>().HasIndex(x => x.Name).IsUnique();
        b.Entity<Product>().Property(x => x.Price).HasPrecision(12, 2);
        b.Entity<Product>().HasOne(x => x.Category).WithMany(x => x.Products).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<CustomToy>().Property(x => x.FinalPrice).HasPrecision(12, 2);
        b.Entity<CustomToy>().HasOne(x => x.Owner).WithMany(x => x.CustomToys).HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Cart>().HasIndex(x => x.BuyerId).IsUnique();
        b.Entity<Cart>().HasOne(x => x.Buyer).WithOne(x => x.Cart).HasForeignKey<Cart>(x => x.BuyerId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<CartItem>().HasOne(x => x.Cart).WithMany(x => x.Items).HasForeignKey(x => x.CartId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<CartItem>().HasOne(x => x.Product).WithMany(x => x.CartItems).HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<CartItem>().HasOne(x => x.CustomToy).WithMany().HasForeignKey(x => x.CustomToyId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<CartItem>().ToTable(t => t.HasCheckConstraint("CK_CartItem_OneSource", "(ProductId IS NULL) <> (CustomToyId IS NULL)"));
        b.Entity<CartItem>().HasIndex(x => new { x.CartId, x.ProductId }).IsUnique();
        b.Entity<CartItem>().HasIndex(x => new { x.CartId, x.CustomToyId }).IsUnique();
        b.Entity<Order>().Property(x => x.TotalAmount).HasPrecision(12, 2);
        b.Entity<Order>().HasIndex(x => x.Number).IsUnique();
        b.Entity<Order>().HasOne(x => x.Buyer).WithMany(x => x.Orders).HasForeignKey(x => x.BuyerId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<OrderItem>().Property(x => x.UnitPrice).HasPrecision(12, 2);
        b.Entity<OrderItem>().Property(x => x.TotalPrice).HasPrecision(12, 2);
        b.Entity<OrderItem>().HasOne(x => x.Order).WithMany(x => x.Items).HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<OrderItem>().HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<OrderItem>().HasOne(x => x.CustomToy).WithMany().HasForeignKey(x => x.CustomToyId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<DeliveryDetails>().HasIndex(x => x.OrderId).IsUnique();
        b.Entity<DeliveryDetails>().HasOne(x => x.Order).WithOne(x => x.Delivery).HasForeignKey<DeliveryDetails>(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Payment>().Property(x => x.Amount).HasPrecision(12, 2);
        b.Entity<Payment>().HasOne(x => x.Order).WithMany(x => x.Payments).HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
    }
}
