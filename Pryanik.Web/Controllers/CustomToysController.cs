using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pryanik.Web.Data;
using Pryanik.Web.Models;
using Pryanik.Web.Services;
using Pryanik.Web.ViewModels;

namespace Pryanik.Web.Controllers;

[Authorize(Roles = ShopRoles.Buyer)]
public class CustomToysController(ShopDbContext db, IToyPricingService pricing, ICartService carts) : Controller
{
    [HttpGet]
    public IActionResult Create()
    {
        ViewBag.Shapes = ToyPricingService.Shapes;
        ViewBag.Sizes = ToyPricingService.Sizes;
        ViewBag.Materials = ToyPricingService.Materials;
        ViewBag.Colors = ToyPricingService.Colors;
        return View(new CustomToyViewModel { Name = "Моя новогодняя игрушка" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CustomToyViewModel form)
    {
        if (!pricing.ParametersAreValid(form.Shape, form.Size, form.Material, form.Color))
            ModelState.AddModelError("", "Выберите доступные параметры игрушки.");
        if (!ModelState.IsValid)
        {
            ViewBag.Shapes = ToyPricingService.Shapes;
            ViewBag.Sizes = ToyPricingService.Sizes;
            ViewBag.Materials = ToyPricingService.Materials;
            ViewBag.Colors = ToyPricingService.Colors;
            return View(form);
        }
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var toy = new CustomToy
        {
            OwnerId = userId, Name = form.Name.Trim(), Shape = form.Shape,
            Size = form.Size, Material = form.Material, Color = form.Color,
            Inscription = form.Inscription?.Trim(),
            FinalPrice = pricing.Calculate(form.Shape, form.Size, form.Material, form.Color, form.Inscription)
        };
        db.CustomToys.Add(toy);
        await db.SaveChangesAsync();
        var (ok, message) = await carts.AddCustomToyAsync(userId, toy.Id);
        TempData[ok ? "Success" : "Error"] = ok ? "Игрушка создана и добавлена в корзину." : message;
        return RedirectToAction("Index", "Cart");
    }
}
