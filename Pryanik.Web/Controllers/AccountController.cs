using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Pryanik.Web.Models;
using Pryanik.Web.ViewModels;

namespace Pryanik.Web.Controllers;

public class AccountController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn) : Controller
{
    [HttpGet, AllowAnonymous]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel form)
    {
        if (!ModelState.IsValid) return View(form);
        if (await users.FindByNameAsync(form.Login.Trim()) != null)
        {
            ModelState.AddModelError(nameof(form.Login), "Логин уже занят.");
            return View(form);
        }
        var user = new ApplicationUser
        {
            UserName = form.Login.Trim(), LastName = form.LastName.Trim(), FirstName = form.FirstName.Trim(),
            MiddleName = form.MiddleName?.Trim(), PhoneNumber = form.Phone.Trim()
        };
        var result = await users.CreateAsync(user, form.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);
            return View(form);
        }
        var role = await users.AddToRoleAsync(user, ShopRoles.Buyer);
        if (!role.Succeeded) throw new InvalidOperationException("Не удалось назначить роль покупателя.");
        await signIn.SignInAsync(user, isPersistent: false);
        TempData["Success"] = "Добро пожаловать в «Пряник»!";
        return RedirectToAction("Index", "Catalog");
    }

    [HttpGet, AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel form, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        if (!ModelState.IsValid) return View(form);
        var user = await users.FindByNameAsync(form.Login.Trim());
        if (user is null || user.IsDeleted)
        {
            ModelState.AddModelError("", "Неверный логин или пароль.");
            return View(form);
        }
        var result = await signIn.PasswordSignInAsync(user, form.Password, form.RememberMe, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            ModelState.AddModelError("", result.IsLockedOut ? "Вход временно заблокирован." : "Неверный логин или пароль.");
            return View(form);
        }
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Action("Index", "Home")!);
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied() => View();
}
