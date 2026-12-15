using System;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace OnlineExamsSystem.Data
{
    /// <summary>
    /// Thread-safe, per-request session accessor backed by ASP.NET Core HttpContext Claims.
    /// Replaces static WinForms globals so concurrent browser sessions never collide.
    /// </summary>
    public static class SessionManager
    {
        private static IHttpContextAccessor _httpContextAccessor;

        public static void Configure(IHttpContextAccessor accessor)
        {
            _httpContextAccessor = accessor;
        }

        private static ClaimsPrincipal CurrentPrincipal => _httpContextAccessor?.HttpContext?.User;

        public static int CurrentUserId
        {
            get
            {
                string val = CurrentPrincipal?.FindFirstValue(ClaimTypes.NameIdentifier);
                return int.TryParse(val, out int id) ? id : 0;
            }
        }

        public static string CurrentUserName =>
            CurrentPrincipal?.FindFirstValue(ClaimTypes.Name) ?? string.Empty;

        public static string CurrentEmail =>
            CurrentPrincipal?.FindFirstValue(ClaimTypes.Email) ?? string.Empty;

        public static int CurrentRoleId
        {
            get
            {
                string val = CurrentPrincipal?.FindFirstValue("RoleId");
                return int.TryParse(val, out int id) ? id : 0;
            }
        }

        public static string CurrentRoleName =>
            CurrentPrincipal?.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

        public static bool IsLoggedIn =>
            CurrentPrincipal?.Identity?.IsAuthenticated == true && CurrentUserId > 0;

        public static bool IsAdmin =>
            CurrentRoleId == 1 ||
            (CurrentRoleName != null &&
             CurrentRoleName.Contains("Admin", StringComparison.OrdinalIgnoreCase) &&
             !CurrentRoleName.Contains("Staff", StringComparison.OrdinalIgnoreCase));

        public static bool IsStaff =>
            CurrentRoleId == 2 ||
            (CurrentRoleName != null && CurrentRoleName.Contains("Staff", StringComparison.OrdinalIgnoreCase));

        public static bool IsCandidate =>
            CurrentRoleId == 3 ||
            (CurrentRoleName != null && CurrentRoleName.Contains("Candidate", StringComparison.OrdinalIgnoreCase));

        public static string GetClientIp()
        {
            return _httpContextAccessor?.HttpContext?.Connection?.RemoteIpAddress?.ToString() ?? "127.0.0.1";
        }

        // Kept as no-ops for compatibility with shared AuthService calls;
        // actual sign-in / sign-out happens via HttpContext.SignInAsync / SignOutAsync in AccountController.
        public static void SetSession(int userId, string fullName, string email, int roleId, string roleName) { }
        public static void ClearSession() { }
    }
}
