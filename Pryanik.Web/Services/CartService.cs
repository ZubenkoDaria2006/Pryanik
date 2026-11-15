using Microsoft.EntityFrameworkCore;
using Pryanik.Web.Data;
using Pryanik.Web.Models;

namespace Pryanik.Web.Services;

public interface ICartService
{
    Task<Cart> LoadAsync(string buyerId);
    Task<(bool Ok, string Message)> AddProductAsync(string buyerId, int productId, int quantity);
    Task<(bool Ok, string Message)> AddCustomToyAsync(string buyerId, int customToyId);
    Task<(bool Ok, string Message)> ChangeQuantityAsync(string buyerId, int itemId, int quantity);
    Task RemoveAsync(string buyerId, int itemId);
    Task ClearAsync(string buyerId);
}

public class CartService(ShopDbContext db) : ICartService
{
    public async Task<Cart> LoadAsync(string buyerId)
    {
        var cart = await db.Carts.Include(x => x.Items).ThenInclude(x => x.Product)
            .Include(x => x.Items).ThenInclude(x => x.CustomToy)
            .SingleOrDefaultAsync(x => x.BuyerId == buyerId);
        if (cart != null) return cart;
        cart = new Cart { BuyerId = buyerId };
        db.Carts.Add(cart);
        await db.SaveChangesAsync();
        return cart;
    }

    public async Task<(bool Ok, string Message)> AddProductAsync(string buyerId, int productId, int quantity)
    {
        if (quantity < 1 || quantity > 100) return (false, "Количество должно быть от 1 до 100.");
        var product = await db.Products.SingleOrDefaultAsync(x => x.Id == productId && !x.IsArchived);
        if (product is null) return (false, "Товар не найден.");
        var cart = await LoadAsync(buyerId);
        var item = cart.Items.FirstOrDefault(x => x.ProductId == productId);
        var wanted = (item?.Quantity ?? 0) + quantity;
        if (wanted > product.StockQuantity || wanted > 100)
            return (false, "На складе недостаточно товара для выбранного количества.");
        if (item is null) cart.Items.Add(new CartItem { ProductId = productId, Quantity = wanted });
        else item.Quantity = wanted;
        await db.SaveChangesAsync();
        return (true, "Товар добавлен в корзину.");
    }

    public async Task<(bool Ok, string Message)> AddCustomToyAsync(string buyerId, int customToyId)
    {
        var toy = await db.CustomToys.SingleOrDefaultAsync(x => x.Id == customToyId && x.OwnerId == buyerId);
        if (toy is null) return (false, "Индивидуальная игрушка не найдена.");
        var cart = await LoadAsync(buyerId);
        if (cart.Items.Any(x => x.CustomToyId == customToyId))
            return (false, "Эта игрушка уже находится в корзине.");
        cart.Items.Add(new CartItem { CustomToyId = customToyId, Quantity = 1 });
        await db.SaveChangesAsync();
        return (true, "Индивидуальная игрушка добавлена в корзину.");
    }

    public async Task<(bool Ok, string Message)> ChangeQuantityAsync(string buyerId, int itemId, int quantity)
    {
        if (quantity < 1 || quantity > 100) return (false, "Количество должно быть от 1 до 100.");
        var cart = await LoadAsync(buyerId);
        var item = cart.Items.FirstOrDefault(x => x.Id == itemId);
        if (item is null) return (false, "Позиция не найдена.");
        if (item.CustomToyId != null && quantity != 1) return (false, "Индивидуальная игрушка существует в одном экземпляре.");
        if (item.ProductId != null && (item.Product is null || item.Product.IsArchived || item.Product.StockQuantity < quantity))
            return (false, "Не хватает товара на складе.");
        item.Quantity = quantity;
        await db.SaveChangesAsync();
        return (true, "Количество обновлено.");
    }

    public async Task RemoveAsync(string buyerId, int itemId)
    {
        var cart = await LoadAsync(buyerId);
        var item = cart.Items.FirstOrDefault(x => x.Id == itemId);
        if (item is null) return;
        db.CartItems.Remove(item);
        await db.SaveChangesAsync();
    }

    public async Task ClearAsync(string buyerId)
    {
        var cart = await LoadAsync(buyerId);
        db.CartItems.RemoveRange(cart.Items);
        await db.SaveChangesAsync();
    }
}
