using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using PruebaTecnica.Models;
using PruebaTecnica.Services;
using System.Security.Claims;

namespace PruebaTecnica.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserService _userService;

        public AccountController(UserService userService)
        {
            _userService = userService;
        }

        [HttpGet("login")]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpGet("/")]
        [HttpGet("Account/Welcome")]
        public IActionResult Welcome(string? name = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            ViewBag.Name = name ?? "July";
            return View();
        }

        [HttpPost("login")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
                return View(model);

            // Check lockout before validating password
            var existing = await _userService.GetByUsernameAsync(model.Username);
            if (existing?.IsLockedOut == true)
            {
                var mins = (int)Math.Ceiling(existing.RemainingLockout!.Value.TotalMinutes);
                return RedirectToAction("Blocked", new
                {
                    username = model.Username,
                    minutes = mins
                });
            }

            var (user, error) = await _userService.ValidateUserAsync(model.Username, model.Password);

            if (user == null)
            {
                // If now locked after this attempt, show blocked screen
                var updated = await _userService.GetByUsernameAsync(model.Username);
                if (updated?.IsLockedOut == true)
                {
                    var mins = (int)Math.Ceiling(updated.RemainingLockout!.Value.TotalMinutes);
                    return RedirectToAction("Blocked", new
                    {
                        username = model.Username,
                        minutes = mins
                    });
                }

                ModelState.AddModelError(string.Empty, error ?? "Usuario o contraseña incorrectos.");
                return View(model);
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim("FullName", user.FullName ?? user.Username),
                new Claim(ClaimTypes.Role, user.Role)
            };

            var identity = new ClaimsIdentity(claims, "CookieAuth");
            var principal = new ClaimsPrincipal(identity);

            var authProps = new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,
                ExpiresUtc = model.RememberMe
                    ? DateTimeOffset.UtcNow.AddDays(30)
                    : DateTimeOffset.UtcNow.AddHours(8)
            };

            await HttpContext.SignInAsync("CookieAuth", principal, authProps);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult Blocked(string? username, int minutes = 30)
        {
            ViewBag.Username = username;
            ViewBag.Minutes = minutes;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("CookieAuth");
            return RedirectToAction("Login", "Account");
        }
    }
}
