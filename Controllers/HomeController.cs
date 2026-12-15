using Microsoft.AspNetCore.Mvc;
using OnlineExamsSystem.Data;

namespace OnlineExamsSystem.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            if (User?.Identity?.IsAuthenticated == true)
            {
                if (SessionManager.IsAdmin || SessionManager.IsStaff)
                    return RedirectToAction("Dashboard", "Admin");

                return RedirectToAction("Dashboard", "Candidate");
            }

            return RedirectToAction("Login", "Account");
        }

        public IActionResult Error()
        {
            return View();
        }
    }
}
