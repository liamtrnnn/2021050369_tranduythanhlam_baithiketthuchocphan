using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyKetQua.Web.Application.Abstractions;
using QuanLyKetQua.Web.Application.Commands;

namespace QuanLyKetQua.Web.Controllers;

public class AccountController(IDispatcher dispatcher) : AppController(dispatcher)
{
    [HttpGet, AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginCommand());
    }

    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> Login(LoginCommand command, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (ModelState.IsValid)
        {
            var result = await Dispatcher.Send(command);
            if (result.Ok)
                return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction("Index", "Home");
            ModelState.AddModelError("", result.Message);
        }
        return View(command);
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await Dispatcher.Send(new LogoutCommand());
        return RedirectToAction(nameof(Login));
    }

    public IActionResult AccessDenied() => View();
}
