using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineExamsSystem.Data;
using OnlineExamsSystem.Models;
using OnlineExamsSystem.Services;

namespace OnlineExamsSystem.Controllers
{
    public class AccountController : Controller
    {
        private readonly AuthService _authService;

        public AccountController(AuthService authService)
        {
            _authService = authService;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string returnUrl = null)
        {
            if (User?.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            bool dbOk = DatabaseHelper.TestConnection(out string dbErr);
            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginViewModel
            {
                DbConnected = dbOk,
                DbStatusMessage = dbOk
                    ? "XAMPP MySQL Connected (online_exams_db @ localhost:3306)"
                    : $"MySQL Connection Error: {dbErr}"
            });
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string returnUrl = null)
        {
            bool dbOk = DatabaseHelper.TestConnection(out string dbErr);
            model.DbConnected = dbOk;
            model.DbStatusMessage = dbOk
                ? "XAMPP MySQL Connected (online_exams_db @ localhost:3306)"
                : $"MySQL Connection Error: {dbErr}";

            if (!ModelState.IsValid)
                return View(model);

            if (!_authService.Login(model.Email, model.Password, out User user, out string error))
            {
                ModelState.AddModelError(string.Empty, error);
                return View(model);
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.RoleName),
                new Claim("RoleId", user.RoleId.ToString())
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity),
                new AuthenticationProperties { IsPersistent = true });

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            if (user.RoleId == 1 || user.RoleId == 2)
                return RedirectToAction("Dashboard", "Admin");

            return RedirectToAction("Dashboard", "Candidate");
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register()
        {
            return View(new RegisterViewModel());
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public IActionResult Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            bool success = _authService.Register(
                model.FullName,
                model.Email,
                model.PhoneNumber,
                model.EducationalBackground,
                model.ProfessionalCredentials,
                model.Password,
                out string _,
                out string error);

            if (!success)
            {
                ModelState.AddModelError(string.Empty, error);
                return View(model);
            }

            TempData["SuccessMessage"] = "Account created! A 6-digit verification code has been sent to your registered email inbox.";
            return RedirectToAction("VerifyEmail", new { email = model.Email.Trim().ToLowerInvariant() });
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult VerifyEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return RedirectToAction("Login");

            ViewBag.SmtpConfigured = !string.IsNullOrWhiteSpace(EmailService.SmtpUsername)
                                  && !string.IsNullOrWhiteSpace(EmailService.SmtpPassword);

            return View(new VerifyEmailViewModel { Email = email });
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public IActionResult VerifyEmail(VerifyEmailViewModel model)
        {
            ViewBag.SmtpConfigured = !string.IsNullOrWhiteSpace(EmailService.SmtpUsername)
                                  && !string.IsNullOrWhiteSpace(EmailService.SmtpPassword);

            if (string.IsNullOrWhiteSpace(model.Code))
            {
                ModelState.AddModelError(nameof(model.Code), "Please enter the 6-digit verification code from your inbox.");
                return View(model);
            }

            if (_authService.VerifyEmail(model.Email, model.Code, out string err))
            {
                TempData["SuccessMessage"] = "Email verified successfully! You can now sign in to schedule exams.";
                return RedirectToAction("Login");
            }

            ModelState.AddModelError(string.Empty, err);
            return View(model);
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public IActionResult ResendVerification(string email)
        {
            if (_authService.ResendVerificationCode(email, out _, out string err))
            {
                TempData["SuccessMessage"] = "A new 6-digit verification code has been dispatched to your inbox.";
            }
            else
            {
                TempData["ErrorMessage"] = err;
            }
            return RedirectToAction("VerifyEmail", new { email });
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult ForgotPassword()
        {
            return View(new ForgotPasswordViewModel());
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public IActionResult ForgotPassword(ForgotPasswordViewModel model, string submitAction)
        {
            if (submitAction == "SendOtp")
            {
                if (string.IsNullOrWhiteSpace(model.Email))
                {
                    ModelState.AddModelError(nameof(model.Email), "Please enter your registered email address.");
                    return View(model);
                }

                if (_authService.GeneratePasswordResetOtp(model.Email, out _, out string err))
                {
                    model.OtpSent = true;
                    TempData["SuccessMessage"] = $"An OTP recovery code has been sent to {model.Email}. Please check your inbox.";
                }
                else
                {
                    ModelState.AddModelError(string.Empty, err);
                }
                return View(model);
            }

            // Reset password with OTP
            model.OtpSent = true;
            if (string.IsNullOrWhiteSpace(model.Otp))
            {
                ModelState.AddModelError(nameof(model.Otp), "Please enter the 6-digit OTP code.");
                return View(model);
            }
            if (string.IsNullOrWhiteSpace(model.NewPassword) || model.NewPassword.Length < 6)
            {
                ModelState.AddModelError(nameof(model.NewPassword), "New password must be at least 6 characters long.");
                return View(model);
            }
            if (model.NewPassword != model.ConfirmNewPassword)
            {
                ModelState.AddModelError(nameof(model.ConfirmNewPassword), "New passwords do not match.");
                return View(model);
            }

            if (_authService.ResetPasswordWithOtp(model.Email, model.Otp, model.NewPassword, out string resetErr))
            {
                TempData["SuccessMessage"] = "Your password has been reset successfully. You may now sign in.";
                return RedirectToAction("Login");
            }

            ModelState.AddModelError(string.Empty, resetErr);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            if (SessionManager.CurrentUserId > 0)
            {
                AuditService.LogAction(SessionManager.CurrentUserId, "USER_LOGOUT", $"User {SessionManager.CurrentEmail} signed out.");
            }
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
