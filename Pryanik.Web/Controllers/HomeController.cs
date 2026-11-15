using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pryanik.Web.Data;

namespace Pryanik.Web.Controllers;

public class HomeController(ShopDbContext db) : Controller
{
    public async Task<IActionResult> Index() => View(await db.Products.AsNoTracking()
        .Where(x => !x.IsArchived).OrderBy(x => x.Id).Take(6).ToListAsync());
    public IActionResult Error() => View();
}
