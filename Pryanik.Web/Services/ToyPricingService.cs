using Pryanik.Web.Models;

namespace Pryanik.Web.Services;

public interface IToyPricingService
{
    decimal Calculate(string shape, string size, string material, string color, string? inscription);
    bool ParametersAreValid(string shape, string size, string material, string color);
}

public class ToyPricingService : IToyPricingService
{
    public const decimal BasePrice = 690m;
    public static readonly IReadOnlyDictionary<string, decimal> Shapes = new Dictionary<string, decimal>
    {
        ["Шар"] = 0m, ["Звезда"] = 80m, ["Сердце"] = 120m, ["Пряник"] = 150m
    };
    public static readonly IReadOnlyDictionary<string, decimal> Sizes = new Dictionary<string, decimal>
    {
        ["Маленький"] = 0m, ["Средний"] = 130m, ["Большой"] = 270m
    };
    public static readonly IReadOnlyDictionary<string, decimal> Materials = new Dictionary<string, decimal>
    {
        ["Пластик"] = 0m, ["Дерево"] = 190m, ["Стекло"] = 350m
    };
    public static readonly IReadOnlyList<string> Colors = ["Красный", "Зелёный", "Золотой", "Белый", "Синий"];

    public bool ParametersAreValid(string shape, string size, string material, string color) =>
        Shapes.ContainsKey(shape) && Sizes.ContainsKey(size) && Materials.ContainsKey(material) && Colors.Contains(color);

    public decimal Calculate(string shape, string size, string material, string color, string? inscription)
    {
        if (!ParametersAreValid(shape, size, material, color))
            throw new ArgumentException("Выбран недопустимый параметр игрушки.");
        if (inscription?.Length > 60) throw new ArgumentException("Слишком длинная надпись.");
        return BasePrice + Shapes[shape] + Sizes[size] + Materials[material]
            + (string.IsNullOrWhiteSpace(inscription) ? 0m : 120m);
    }
}
