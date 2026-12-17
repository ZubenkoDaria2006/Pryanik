using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pryanik.Web.Data;
using Pryanik.Web.Models;
using Pryanik.Web.Services;
using Pryanik.Web.ViewModels;

namespace Pryanik.Web.Controllers;

[Authorize(Roles = ShopRoles.Buyer)]
public class OrdersController(ShopDbContext db, ICartService carts, IOrderService orders) : Controller
{
    private string BuyerId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index() => View(await db.Orders.AsNoTracking()
        .Where(o => o.BuyerId == BuyerId).OrderByDescending(o => o.CreatedAtUtc).ToListAsync());

    public async Task<IActionResult> Details(int id)
    {
        var order = await db.Orders.AsNoTracking()
            .Include(o => o.Items).Include(o => o.Delivery).Include(o => o.Payments)
            .SingleOrDefaultAsync(o => o.Id == id && o.BuyerId == BuyerId);
        return order is null ? NotFound() : View(order);
    }

    [HttpGet]
    public async Task<IActionResult> Checkout()
    {
        var cart = await carts.LoadAsync(BuyerId);
        if (cart.Items.Count == 0) return RedirectToAction("Index", "Cart");
        return View(new CheckoutViewModel { Items = cart.Items });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(CheckoutViewModel form)
    {
        if (!ModelState.IsValid)
        {
            form.Items = (await carts.LoadAsync(BuyerId)).Items;
            return View(form);
        }
        var (order, error) = await orders.CheckoutAsync(BuyerId, form);
        if (order is null)
        {
            ModelState.AddModelError("", error);
            form.Items = (await carts.LoadAsync(BuyerId)).Items;
            return View(form);
        }
        TempData["Success"] = $"Заказ {order.Number} оформлен и ожидает оплаты.";
        return RedirectToAction(nameof(Details), new { id = order.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Pay(int id, bool simulateSuccess)
    {
        var (ok, message) = await orders.PayAsync(BuyerId, id, simulateSuccess);
        TempData[ok ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var (ok, message) = await orders.CancelAsync(BuyerId, id);
        TempData[ok ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Details), new { id });
    }
}
