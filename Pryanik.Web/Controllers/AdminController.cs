using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pryanik.Web.Models;
using Pryanik.Web.ViewModels;

namespace Pryanik.Web.Controllers;

[Authorize(Roles = ShopRoles.Administrator)]
public class AdminController(UserManager<ApplicationUser> users) : Controller
{
    public async Task<IActionResult> Index()
    {
        var registered = await users.Users.AsNoTracking().Where(x => !x.IsDeleted)
            .OrderBy(x => x.UserName).ToListAsync();
        var model = new List<UserRoleRow>();
        foreach (var user in registered)
        {
            var role = (await users.GetRolesAsync(user)).FirstOrDefault() ?? "";
            model.Add(new UserRoleRow { User = user, Role = role });
        }
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeRole(string id, string role)
    {
        if (id == users.GetUserId(User)) return ReturnError("Нельзя менять собственную роль.");
        if (role is not (ShopRoles.Buyer or ShopRoles.Manager or ShopRoles.Administrator))
            return ReturnError("Недопустимая роль.");
        var user = await users.FindByIdAsync(id);
        if (user is null || user.IsDeleted) return NotFound();
        var previous = await users.GetRolesAsync(user);
        if (previous.Contains(role)) return RedirectToAction(nameof(Index));
        var removed = await users.RemoveFromRolesAsync(user, previous);
        if (!removed.Succeeded) return ReturnError("Не удалось изменить роль.");
        var added = await users.AddToRoleAsync(user, role);
        if (!added.Succeeded)
        {
            await users.AddToRolesAsync(user, previous);
            return ReturnError("Не удалось назначить новую роль.");
        }
        TempData["Success"] = "Роль пользователя изменена.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        if (id == users.GetUserId(User)) return ReturnError("Нельзя удалить собственную учётную запись.");
        var user = await users.FindByIdAsync(id);
        if (user is null || user.IsDeleted) return NotFound();
        // Мягкое удаление, чтобы не уничтожать оформленные заказы.
        user.IsDeleted = true;
        user.LastName = "Удалённый"; user.FirstName = "пользователь"; user.MiddleName = null;
        user.PhoneNumber = null; user.Email = null;
        user.UserName = $"deleted_{Guid.NewGuid():N}";
        user.LockoutEnabled = true;
        user.LockoutEnd = DateTimeOffset.MaxValue;
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        var result = await users.UpdateAsync(user);
        if (!result.Succeeded) return ReturnError("Не удалось удалить пользователя.");
        TempData["Success"] = "Аккаунт удалён из активных пользователей. История заказов сохранена.";
        return RedirectToAction(nameof(Index));
    }

    private IActionResult ReturnError(string message)
    {
        TempData["Error"] = message;
        return RedirectToAction(nameof(Index));
    }
}
