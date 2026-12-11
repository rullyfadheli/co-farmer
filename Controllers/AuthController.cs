using System.Security.Claims;
using CoFarmer.Entities;
using CoFarmer.Interfaces;
using CoFarmer.Models.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoFarmer.Controllers;

public class AuthController : Controller
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Dashboard");
        }

        return View("Index", new AuthPageViewModel
        {
            ActiveTab = "login",
            ReturnUrl = returnUrl
        });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login([Bind(Prefix = "Login")] LoginRequestDto dto, string? returnUrl = null)
    {
        var vm = new AuthPageViewModel
        {
            ActiveTab = "login",
            ReturnUrl = returnUrl,
            Login = dto
        };

        if (!ModelState.IsValid)
        {
            return View("Index", vm);
        }

        var result = await _authService.ValidateLoginAsync(dto);
        if (!result.Succeeded || result.User == null)
        {
            var key = string.IsNullOrEmpty(result.ErrorField) ? string.Empty : $"Login.{result.ErrorField}";
            ModelState.AddModelError(key, result.ErrorMessage ?? "Email atau kata sandi salah.");
            return View("Index", vm);
        }

        await SignInUserAsync(result.User, dto.RememberMe);

        if (result.DefaultProjectId.HasValue)
        {
            SetActiveProjectCookie(result.DefaultProjectId.Value);
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }
            return RedirectToAction("Index", "Dashboard");
        }

        return RedirectToAction("Create", "Project");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Dashboard");
        }

        return View("Index", new AuthPageViewModel
        {
            ActiveTab = "register"
        });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register([Bind(Prefix = "Register")] RegisterRequestDto dto)
    {
        var vm = new AuthPageViewModel
        {
            ActiveTab = "register",
            Register = dto
        };

        if (!ModelState.IsValid)
        {
            return View("Index", vm);
        }

        var result = await _authService.RegisterUserAsync(dto);
        if (!result.Succeeded || result.User == null)
        {
            var key = string.IsNullOrEmpty(result.ErrorField) ? string.Empty : $"Register.{result.ErrorField}";
            ModelState.AddModelError(key, result.ErrorMessage ?? "Pendaftaran gagal.");
            return View("Index", vm);
        }

        await SignInUserAsync(result.User, rememberMe: true);
        return RedirectToAction("Create", "Project");
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        Response.Cookies.Delete(ProjectController.ActiveProjectCookieName);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    private async Task SignInUserAsync(User user, bool rememberMe)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = rememberMe,
                ExpiresUtc = rememberMe
                    ? DateTimeOffset.UtcNow.AddDays(30)
                    : DateTimeOffset.UtcNow.AddHours(12)
            });
    }

    private void SetActiveProjectCookie(Guid projectId)
    {
        Response.Cookies.Append(ProjectController.ActiveProjectCookieName, projectId.ToString(), new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Expires = DateTimeOffset.UtcNow.AddDays(30)
        });
    }
}