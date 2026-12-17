using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pryanik.Web.Data;
using Pryanik.Web.Models;
using Pryanik.Web.Services;
using Pryanik.Web.ViewModels;

namespace Pryanik.Web.Controllers;

[Authorize(Roles = ShopRoles.Manager)]
public class ManagerController(ShopDbContext db, IOrderService orderService) : Controller
{
    public async Task<IActionResult> Index() => View(await db.Products.Include(x => x.Category).AsNoTracking()
        .Where(x => !x.IsArchived).OrderBy(x => x.Name).ToListAsync());

    public async Task<IActionResult> Create()
    {
        ViewBag.Categories = await db.Categories.OrderBy(x => x.Name).ToListAsync();
        return View("Edit", new ProductEditViewModel());
    }

    public async Task<IActionResult> Edit(int id)
    {
        var product = await db.Products.FindAsync(id);
        if (product is null || product.IsArchived) return NotFound();
        ViewBag.Categories = await db.Categories.OrderBy(x => x.Name).ToListAsync();
        return View(new ProductEditViewModel
        {
            Id = product.Id, Name = product.Name, Description = product.Description,
            Price = product.Price, ImagePath = product.ImagePath, Characteristics = product.Characteristics,
            StockQuantity = product.StockQuantity, CategoryId = product.CategoryId
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(ProductEditViewModel form)
    {
        if (!await db.Categories.AnyAsync(x => x.Id == form.CategoryId))
            ModelState.AddModelError(nameof(form.CategoryId), "Выберите существующую категорию.");
        if (!ModelState.IsValid)
        {
            ViewBag.Categories = await db.Categories.OrderBy(x => x.Name).ToListAsync();
            return View("Edit", form);
        }
        Product? product;
        if (form.Id == 0)
        {
            product = new Product();
            db.Products.Add(product);
        }
        else
        {
            product = await db.Products.SingleOrDefaultAsync(x => x.Id == form.Id && !x.IsArchived);
            if (product is null) return NotFound();
        }
        product.Name = form.Name.Trim();
        product.Description = form.Description.Trim();
        product.Price = form.Price;
        product.ImagePath = string.IsNullOrWhiteSpace(form.ImagePath) ? "/images/toy-default.svg" : form.ImagePath.Trim();
        product.Characteristics = form.Characteristics.Trim();
        product.StockQuantity = form.StockQuantity;
        product.CategoryId = form.CategoryId;
        await db.SaveChangesAsync();
        TempData["Success"] = "Товар сохранён.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await db.Products.FindAsync(id);
        if (product is null) return NotFound();
        product.IsArchived = true;
        await db.SaveChangesAsync();
        TempData["Success"] = "Товар убран из каталога (история заказов сохранена).";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Orders() => View(await db.Orders.Include(x => x.Buyer).AsNoTracking()
        .OrderByDescending(x => x.CreatedAtUtc).ToListAsync());

    public async Task<IActionResult> OrderDetails(int id)
    {
        var order = await db.Orders.Include(x => x.Buyer).Include(x => x.Items)
            .Include(x => x.Delivery).Include(x => x.Payments).AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);
        return order is null ? NotFound() : View(order);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(int id)
    {
        var (ok, message) = await orderService.ConfirmAsync(id);
        TempData[ok ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(OrderDetails), new { id });
    }
}
