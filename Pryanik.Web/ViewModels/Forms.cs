using System.ComponentModel.DataAnnotations;
using Pryanik.Web.Models;

namespace Pryanik.Web.ViewModels;

public class RegisterViewModel
{
    [Required(ErrorMessage = "Укажите фамилию"), MaxLength(80)] public string LastName { get; set; } = "";
    [Required(ErrorMessage = "Укажите имя"), MaxLength(80)] public string FirstName { get; set; } = "";
    [MaxLength(80)] public string? MiddleName { get; set; }
    [Required(ErrorMessage = "Укажите телефон"), Phone] public string Phone { get; set; } = "";
    [Required(ErrorMessage = "Укажите логин"), StringLength(50, MinimumLength = 3)] public string Login { get; set; } = "";
    [Required(ErrorMessage = "Укажите пароль"), DataType(DataType.Password), MinLength(8)] public string Password { get; set; } = "";
    [Required(ErrorMessage = "Подтвердите пароль"), DataType(DataType.Password), Compare(nameof(Password), ErrorMessage = "Пароли не совпадают")]
    public string ConfirmPassword { get; set; } = "";
}

public class LoginViewModel
{
    [Required(ErrorMessage = "Укажите логин")] public string Login { get; set; } = "";
    [Required(ErrorMessage = "Укажите пароль"), DataType(DataType.Password)] public string Password { get; set; } = "";
    public bool RememberMe { get; set; }
}

public class CustomToyViewModel
{
    [Required(ErrorMessage = "Укажите название"), MaxLength(120)] public string Name { get; set; } = "";
    [Required] public string Shape { get; set; } = "Шар";
    [Required] public string Size { get; set; } = "Средний";
    [Required] public string Material { get; set; } = "Пластик";
    [Required] public string Color { get; set; } = "Красный";
    [MaxLength(60)] public string? Inscription { get; set; }
}

public class CheckoutViewModel
{
    [Required(ErrorMessage = "Укажите получателя"), MaxLength(180)] public string Recipient { get; set; } = "";
    [Required(ErrorMessage = "Укажите телефон"), Phone, MaxLength(25)] public string Phone { get; set; } = "";
    [Required(ErrorMessage = "Укажите адрес"), MaxLength(400)] public string Address { get; set; } = "";
    [MaxLength(1000)] public string? Comment { get; set; }
    public List<CartItem> Items { get; set; } = [];
    public decimal Total => Items.Sum(x => x.Total);
}

public class ProductEditViewModel
{
    public int Id { get; set; }
    [Required(ErrorMessage = "Укажите название"), MaxLength(160)] public string Name { get; set; } = "";
    [MaxLength(3000)] public string Description { get; set; } = "";
    [Range(0.01, 1000000, ErrorMessage = "Цена должна быть положительной")] public decimal Price { get; set; }
    [MaxLength(500)] public string ImagePath { get; set; } = "/images/toy-default.svg";
    [MaxLength(500)] public string Characteristics { get; set; } = "";
    [Range(0, 100000)] public int StockQuantity { get; set; }
    [Range(1, int.MaxValue)] public int CategoryId { get; set; }
}

public class UserRoleRow
{
    public ApplicationUser User { get; set; } = null!;
    public string Role { get; set; } = "";
}
