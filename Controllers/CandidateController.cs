using System;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineExamsSystem.Data;
using OnlineExamsSystem.Models;
using OnlineExamsSystem.Services;

namespace OnlineExamsSystem.Controllers
{
    [Authorize]
    public class CandidateController : Controller
    {
        private readonly BookingService _bookingService;

        public CandidateController(BookingService bookingService)
        {
            _bookingService = bookingService;
        }

        public IActionResult Dashboard()
        {
            if (SessionManager.IsAdmin || SessionManager.IsStaff)
                return RedirectToAction("Dashboard", "Admin");

            var bookings = _bookingService.GetCandidateBookings(SessionManager.CurrentUserId);

            var model = new CandidateDashboardViewModel
            {
                CandidateName = SessionManager.CurrentUserName,
                UpcomingCount = bookings.Count(b => b.ExamDate >= DateTime.Today && !b.IsCancelled && !b.IsCompleted),
                ClearedCount = bookings.Count(b => b.IsConfirmed),
                PendingCount = bookings.Count(b => b.IsPendingPayment),
                CompletedCount = bookings.Count(b => b.IsCompleted),
                NextExam = bookings
                    .Where(b => b.ExamDate >= DateTime.Today && !b.IsCancelled && !b.IsCompleted)
                    .OrderBy(b => b.ExamDate)
                    .ThenBy(b => b.StartTime)
                    .FirstOrDefault(),
                RecentBookings = bookings
                    .Where(b => !b.IsCancelled)
                    .OrderBy(b => b.ExamDate)
                    .Take(10)
                    .ToList()
            };

            return View(model);
        }
    }
}
