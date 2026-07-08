using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PruebaTecnica.Models;
using PruebaTecnica.Services;
using System.Diagnostics;

namespace PruebaTecnica.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly UserService _userService;

        public HomeController(UserService userService)
        {
            _userService = userService;
        }

        public async Task<IActionResult> Index()
        {
            var fullName = User.FindFirst("FullName")?.Value ?? User.Identity?.Name ?? "Usuario";
            var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? "User";
            var email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value ?? "";

            ViewBag.FullName = fullName;
            ViewBag.Role = role;
            ViewBag.Email = email;

            if (role != "Admin")
            {
                var user = await _userService.GetByUsernameAsync(User.Identity?.Name ?? "");
                if (user == null) 
                    return RedirectToAction("Login", "Account");
                    
                return View("Profile", user);
            }

            var users = await _userService.GetAllUsersAsync();
            ViewBag.Users = users;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(UserModel model)
        {
            if (User.Identity?.Name != model.Username)
            {
                return Unauthorized();
            }

            try
            {
                var success = await _userService.UpdateUserProfileAsync(model);
                if (success)
                {
                    TempData["SuccessMessage"] = "Su información se ha actualizado correctamente.";
                }
                else
                {
                    TempData["ErrorMessage"] = "No se pudo actualizar la información.";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error al actualizar: {ex.Message}";
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateUser(CreateUserViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Por favor corrija los errores en el formulario.";
                return RedirectToAction("Index");
            }

            var userModel = new UserModel
            {
                Username = model.Username,
                Email = model.Email,
                FullName = model.FullName,
                Role = model.Role
            };

            var (success, error) = await _userService.CreateUserAsync(userModel, model.Password);

            if (!success)
            {
                TempData["ErrorMessage"] = error;
                return RedirectToAction("Index");
            }

            TempData["SuccessMessage"] = "Usuario creado exitosamente.";
            return RedirectToAction("Index");
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
