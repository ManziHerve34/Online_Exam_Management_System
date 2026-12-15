using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineExamsSystem.Data;
using OnlineExamsSystem.Models;
using OnlineExamsSystem.Services;

namespace OnlineExamsSystem.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly AuthService _authService;

        public ProfileController(AuthService authService)
        {
            _authService = authService;
        }

        [HttpGet]
        public IActionResult Index()
        {
            var user = _authService.GetUserById(SessionManager.CurrentUserId);
            if (user == null)
                return RedirectToAction("Login", "Account");

            var model = new ProfileViewModel
            {
                User = user,
                FullName = user.FullName,
                PhoneNumber = user.PhoneNumber,
                EducationalBackground = user.EducationalBackground,
                ProfessionalCredentials = user.ProfessionalCredentials
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateProfile(ProfileViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.FullName))
            {
                TempData["ErrorMessage"] = "Full name is required.";
                return RedirectToAction("Index");
            }

            if (_authService.UpdateProfile(
                SessionManager.CurrentUserId,
                model.FullName,
                model.PhoneNumber,
                model.EducationalBackground,
                model.ProfessionalCredentials,
                out string error))
            {
                TempData["SuccessMessage"] = "Profile updated successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = error;
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ChangePassword(string oldPassword, string newPassword, string confirmNewPassword)
        {
            if (newPassword != confirmNewPassword)
            {
                TempData["ErrorMessage"] = "New password and confirmation do not match.";
                return RedirectToAction("Index");
            }

            if (_authService.ChangePassword(SessionManager.CurrentUserId, oldPassword, newPassword, out string error))
            {
                TempData["SuccessMessage"] = "Your password has been updated securely.";
            }
            else
            {
                TempData["ErrorMessage"] = error;
            }

            return RedirectToAction("Index");
        }
    }
}
