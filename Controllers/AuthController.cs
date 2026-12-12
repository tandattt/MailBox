
using System.Security.Claims;
using Mailbox.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mailbox.Controllers;

public sealed class AuthController(AdminAuthService auth) : Controller
{
    [AllowAnonymous]
    [HttpGet("/login")]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home")!;
        Response.Headers.CacheControl = "no-store";
        ViewBag.ReturnUrl = returnUrl;
        ViewBag.Configured = true;
        return View();
    }

    [AllowAnonymous]
    [HttpPost("/login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginForm form, string? returnUrl, CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";
        ViewBag.ReturnUrl = returnUrl;
        ViewBag.Configured = true;
        if (!ModelState.IsValid)
        {
            ViewBag.Error = "Nhập tài khoản và mật khẩu.";
            return View();
        }
        var result = await auth.TryLoginAsync(form.Username, form.Password,
            HttpContext.Connection.RemoteIpAddress?.ToString(), ct);
        if (!result.Success)
        {
            if (result.LockedFor is { } delay && delay > TimeSpan.Zero)
            {
                Response.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling(delay.TotalSeconds)).ToString();
                Response.StatusCode = StatusCodes.Status429TooManyRequests;
                ViewBag.Error = $"Đăng nhập tạm khóa. Thử lại sau {Math.Ceiling(delay.TotalSeconds)} giây.";
            }
            else ViewBag.Error = "Tài khoản hoặc mật khẩu không đúng.";
            return View();
        }
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, "admin"), new Claim(ClaimTypes.Role, "Admin")],
            CookieAuthenticationDefaults.AuthenticationScheme));
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction("Index", "Home")!;
    }

    [Authorize]
    [HttpPost("/logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }
}


