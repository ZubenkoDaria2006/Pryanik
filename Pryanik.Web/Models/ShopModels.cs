using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Pryanik.Web.Models;

public static class ShopRoles
{
    public const string Buyer = "Buyer";
    public const string Manager = "Manager";
    public const string Administrator = "Administrator";
}

public enum OrderStatus { AwaitingPayment = 0, Paid = 1, Confirmed = 2, Cancelled = 3 }
public enum PaymentStatus { Successful = 1, Failed = 2 }

public static class ShopLabels
{
    public static string Order(OrderStatus status) => status switch
    {
        OrderStatus.AwaitingPayment => "Ожидает оплаты",
        OrderStatus.Paid => "Оплачен",
        OrderStatus.Confirmed => "Подтверждён",
        OrderStatus.Cancelled => "Отменён",
        _ => "Неизвестно"
    };
    public static string Role(string role) => role switch
    {
        ShopRoles.Buyer => "Покупатель",
        ShopRoles.Manager => "Менеджер",
        ShopRoles.Administrator => "Администратор",
        _ => role
    };
}

public class ApplicationUser : IdentityUser
{
    [MaxLength(80)] public string LastName { get; set; } = "";
    [MaxLength(80)] public string FirstName { get; set; } = "";
    [MaxLength(80)] public string? MiddleName { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public bool IsDeleted { get; set; }
    public Cart? Cart { get; set; }
    public List<Order> Orders { get; set; } = [];
    public List<CustomToy> CustomToys { get; set; } = [];
    public string FullName => string.Join(" ", new[] { LastName, FirstName, MiddleName }.Where(x => !string.IsNullOrWhiteSpace(x)));
}

public class Category
{
    public int Id { get; set; }
    [Required, MaxLength(100)] public string Name { get; set; } = "";
    [MaxLength(500)] public string Description { get; set; } = "";
    public List<Product> Products { get; set; } = [];
}

public class Product
{
    public int Id { get; set; }
    [Required, MaxLength(160)] public string Name { get; set; } = "";
    [MaxLength(3000)] public string Description { get; set; } = "";
    [Range(0.01, 1000000)] public decimal Price { get; set; }
    [MaxLength(500)] public string ImagePath { get; set; } = "/images/toy-default.svg";
    [MaxLength(500)] public string Characteristics { get; set; } = "";
    [Range(0, 100000)] public int StockQuantity { get; set; }
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public bool IsArchived { get; set; }
    public List<CartItem> CartItems { get; set; } = [];
}

public class CustomToy
{
    public int Id { get; set; }
    public string OwnerId { get; set; } = "";
    public ApplicationUser Owner { get; set; } = null!;
    [Required, MaxLength(120)] public string Name { get; set; } = "";
    [Required, MaxLength(30)] public string Color { get; set; } = "";
    [Required, MaxLength(30)] public string Material { get; set; } = "";
    [Required, MaxLength(30)] public string Size { get; set; } = "";
    [Required, MaxLength(30)] public string Shape { get; set; } = "";
    [MaxLength(60)] public string? Inscription { get; set; }
    public decimal FinalPrice { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string Summary => $"{Shape}, {Size}, {Material}, {Color}" + (string.IsNullOrWhiteSpace(Inscription) ? "" : $", надпись: {Inscription}");
}

public class Cart
{
    public int Id { get; set; }
    public string BuyerId { get; set; } = "";
    public ApplicationUser Buyer { get; set; } = null!;
    public List<CartItem> Items { get; set; } = [];
}

public class CartItem
{
    public int Id { get; set; }
    public int CartId { get; set; }
    public Cart Cart { get; set; } = null!;
    public int? ProductId { get; set; }
    public Product? Product { get; set; }
    public int? CustomToyId { get; set; }
    public CustomToy? CustomToy { get; set; }
    [Range(1, 100)] public int Quantity { get; set; }
    public decimal UnitPrice => Product?.Price ?? CustomToy?.FinalPrice ?? 0m;
    public string DisplayName => Product?.Name ?? CustomToy?.Name ?? "Товар недоступен";
    public decimal Total => UnitPrice * Quantity;
}

public class Order
{
    public int Id { get; set; }
    [Required, MaxLength(40)] public string Number { get; set; } = "";
    public string BuyerId { get; set; } = "";
    public ApplicationUser Buyer { get; set; } = null!;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public decimal TotalAmount { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.AwaitingPayment;
    public DeliveryDetails Delivery { get; set; } = null!;
    public List<OrderItem> Items { get; set; } = [];
    public List<Payment> Payments { get; set; } = [];
}

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public int? ProductId { get; set; }
    public Product? Product { get; set; }
    public int? CustomToyId { get; set; }
    public CustomToy? CustomToy { get; set; }
    [Required, MaxLength(160)] public string ProductName { get; set; } = "";
    [MaxLength(500)] public string CustomizationSummary { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal TotalPrice { get; set; }
}

public class DeliveryDetails
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;
    [Required, MaxLength(180)] public string Recipient { get; set; } = "";
    [Required, MaxLength(25)] public string Phone { get; set; } = "";
    [Required, MaxLength(400)] public string Address { get; set; } = "";
    [MaxLength(1000)] public string? Comment { get; set; }
}

public class Payment
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public decimal Amount { get; set; }
    public PaymentStatus Status { get; set; }
    [MaxLength(30)] public string Method { get; set; } = "Демонстрационная оплата";
}
