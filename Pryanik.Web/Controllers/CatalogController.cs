using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pryanik.Web.Data;

namespace Pryanik.Web.Controllers;

public class CatalogController(ShopDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? search, int? categoryId)
    {
        var products = db.Products.Include(x => x.Category).AsNoTracking().Where(x => !x.IsArchived);
        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();
            products = products.Where(x => x.Name.Contains(search));
        }
        if (categoryId.HasValue) products = products.Where(x => x.CategoryId == categoryId.Value);
        ViewBag.Categories = await db.Categories.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
        ViewBag.Search = search;
        ViewBag.CategoryId = categoryId;
        return View(await products.OrderBy(x => x.Name).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var product = await db.Products.Include(x => x.Category).AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsArchived);
        return product is null ? NotFound() : View(product);
    }
}
