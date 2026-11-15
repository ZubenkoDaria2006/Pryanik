using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Pryanik.Web.Models;

namespace Pryanik.Web.Data;

public static class ShopDataInitializer
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        var db = services.GetRequiredService<ShopDbContext>();
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        foreach (var role in new[] { ShopRoles.Buyer, ShopRoles.Manager, ShopRoles.Administrator })
            if (!await roles.RoleExistsAsync(role))
            {
                var result = await roles.CreateAsync(new IdentityRole(role));
                if (!result.Succeeded) throw new InvalidOperationException("Не удалось создать роль " + role);
            }

        if (!await db.Categories.AnyAsync())
        {
            var tree = new Category { Name = "Ёлочные украшения", Description = "Игрушки для новогодней ёлки" };
            var decor = new Category { Name = "Праздничный декор", Description = "Украшения для дома" };
            var sets = new Category { Name = "Подарочные наборы", Description = "Наборы украшений" };
            db.Categories.AddRange(tree, decor, sets);
            db.Products.AddRange(
                Make("Звезда Рождественская", "Золотая звезда с рельефным узором.", 790, 18, tree, "star", "Золото; 12 см"),
                Make("Шар Зимний вечер", "Синий ёлочный шар со снежинками.", 690, 24, tree, "ball", "Синий; 8 см"),
                Make("Пряничный человечек", "Ёлочная игрушка в форме имбирного пряника.", 890, 16, tree, "ginger", "Коричневый; 11 см", "png"),
                Make("Снежинка Сканди", "Белая ажурная снежинка из дерева.", 590, 30, tree, "snow", "Дерево; 10 см"),
                Make("Домик в снегу", "Миниатюрный деревянный домик для украшения дома.", 1190, 10, decor, "house", "Дерево; 14 см"),
                Make("Олень Северный", "Игрушка с силуэтом северного оленя.", 990, 16, tree, "deer", "Дерево; 11 см"),
                Make("Колокольчик Праздник", "Золотистый декоративный колокольчик.", 650, 20, tree, "bell", "Золотой; 9 см"),
                Make("Носочек с сюрпризом", "Яркий текстильный декор для праздничного интерьера.", 850, 14, decor, "sock", "Ткань; 18 см"),
                Make("Набор Тёплый декабрь", "Набор из трёх украшений в подарочной коробке.", 1990, 12, sets, "set", "3 игрушки; подарочный набор"),
                Make("Сердце Ручная работа", "Красное сердечко с узором для уютного праздника.", 750, 22, tree, "heart", "Красный; 10 см")
            );
            await db.SaveChangesAsync();
        }
        await SeedStaffAccountAsync(users, configuration, "ManagerUser", "ManagerPassword", ShopRoles.Manager);
        await SeedStaffAccountAsync(users, configuration, "AdminUser", "AdminPassword", ShopRoles.Administrator);
    }

    private static Product Make(string name, string desc, decimal price, int stock, Category cat, string image, string chr, string ext = "svg") => new()
    {
        Name = name, Description = desc, Price = price, StockQuantity = stock,
        Category = cat, ImagePath = $"/images/{image}.{ext}", Characteristics = chr
    };

    private static async Task SeedStaffAccountAsync(UserManager<ApplicationUser> users, IConfiguration config,
        string loginKey, string passwordKey, string role)
    {
        var login = config[$"InitialAccounts:{loginKey}"];
        var password = config[$"InitialAccounts:{passwordKey}"];
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password)) return;
        var existing = await users.FindByNameAsync(login);
        if (existing != null) return;
        var user = new ApplicationUser { UserName = login, FirstName = "Сотрудник", LastName = ShopLabels.Role(role), EmailConfirmed = true };
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
            throw new InvalidOperationException("Ошибка создания учётной записи " + role + ": " + string.Join(", ", result.Errors.Select(x => x.Description)));
        var roleResult = await users.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded) throw new InvalidOperationException("Ошибка назначения роли " + role);
    }
}
