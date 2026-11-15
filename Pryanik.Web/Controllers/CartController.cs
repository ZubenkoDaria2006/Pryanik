using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pryanik.Web.Models;
using Pryanik.Web.Services;

namespace Pryanik.Web.Controllers;

[Authorize(Roles = ShopRoles.Buyer)]
public class CartController(ICartService carts) : Controller
{
    private string BuyerId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    public async Task<IActionResult> Index() => View(await carts.LoadAsync(BuyerId));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity = 1)
    {
        var (ok, message) = await carts.AddProductAsync(BuyerId, productId, quantity);
        TempData[ok ? "Success" : "Error"] = message;
        return RedirectToAction("Index");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddCustom(int customToyId)
    {
        var (ok, message) = await carts.AddCustomToyAsync(BuyerId, customToyId);
        TempData[ok ? "Success" : "Error"] = message;
        return RedirectToAction("Index");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int itemId, int quantity)
    {
        var (ok, message) = await carts.ChangeQuantityAsync(BuyerId, itemId, quantity);
        TempData[ok ? "Success" : "Error"] = message;
        return RedirectToAction("Index");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int itemId)
    {
        await carts.RemoveAsync(BuyerId, itemId);
        TempData["Success"] = "Позиция удалена из корзины.";
        return RedirectToAction("Index");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Clear()
    {
        await carts.ClearAsync(BuyerId);
        TempData["Success"] = "Корзина очищена.";
        return RedirectToAction("Index");
    }
}
