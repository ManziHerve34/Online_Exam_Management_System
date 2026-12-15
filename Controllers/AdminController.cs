using System;
using System.Data;
using System.Linq;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineExamsSystem.Data;
using OnlineExamsSystem.Models;
using OnlineExamsSystem.Services;

namespace OnlineExamsSystem.Controllers
{
    [Authorize(Roles = "System Administrator,Admin Staff")]
    public class AdminController : Controller
    {
        private readonly ReportService _reportService;
        private readonly PaymentService _paymentService;
        private readonly ExamService _examService;
        private readonly VenueService _venueService;
        private readonly ScheduleService _scheduleService;
        private readonly AuthService _authService;

        public AdminController(
            ReportService reportService,
            PaymentService paymentService,
            ExamService examService,
            VenueService venueService,
            ScheduleService scheduleService,
            AuthService authService)
        {
            _reportService = reportService;
            _paymentService = paymentService;
            _examService = examService;
            _venueService = venueService;
            _scheduleService = scheduleService;
            _authService = authService;
        }

        public IActionResult Dashboard()
        {
            var model = new AdminDashboardViewModel
            {
                Stats = _reportService.GetDashboardStats(),
                PendingBookings = _paymentService.GetBookingsForOversight(null, null, "Pending Payment").Take(15).ToList()
            };
            return View(model);
        }

        [HttpGet]
        public IActionResult Payments(int? venueId, DateTime? examDate, string statusFilter = "Pending Payment")
        {
            var model = new PaymentOversightViewModel
            {
                VenueId = venueId,
                ExamDate = examDate,
                StatusFilter = statusFilter,
                Venues = _venueService.GetAllVenues(),
                Bookings = _paymentService.GetBookingsForOversight(venueId, examDate, statusFilter),
                PaymentHistory = _paymentService.GetAllPayments()
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RecordPayment(int bookingId, decimal amountPaid, string paymentMethod, string remarks)
        {
            if (_paymentService.RecordAndVerifyPayment(
                bookingId,
                amountPaid,
                paymentMethod,
                remarks,
                SessionManager.CurrentUserId,
                out string receiptNumber,
                out string error))
            {
                TempData["SuccessMessage"] = $"On-site payment verified and cleared for exam! Receipt Number: {receiptNumber}";
            }
            else
            {
                TempData["ErrorMessage"] = error;
            }
            return RedirectToAction("Payments");
        }

        [HttpGet]
        public IActionResult Exams()
        {
            var model = new AdminExamsViewModel
            {
                Exams = _examService.GetAllExams(activeOnly: false),
                Categories = _examService.GetCategories()
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SaveExam(Exam exam)
        {
            bool ok;
            string error;
            if (exam.ExamId > 0)
                ok = _examService.UpdateExam(exam, out error);
            else
                ok = _examService.CreateExam(exam, out error);

            if (ok)
                TempData["SuccessMessage"] = exam.ExamId > 0 ? "Exam updated successfully." : "New certification exam created.";
            else
                TempData["ErrorMessage"] = error;

            return RedirectToAction("Exams");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteExam(int examId)
        {
            if (_examService.DeleteExam(examId, out string error))
                TempData["SuccessMessage"] = "Exam removed/deactivated successfully.";
            else
                TempData["ErrorMessage"] = error;

            return RedirectToAction("Exams");
        }

        [HttpGet]
        public IActionResult Venues()
        {
            return View(_venueService.GetAllVenues(activeOnly: false));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SaveVenue(Venue venue)
        {
            bool ok;
            string error;
            if (venue.VenueId > 0)
                ok = _venueService.UpdateVenue(venue, out error);
            else
                ok = _venueService.CreateVenue(venue, out error);

            if (ok)
                TempData["SuccessMessage"] = venue.VenueId > 0 ? "Test center updated." : "New test center created.";
            else
                TempData["ErrorMessage"] = error;

            return RedirectToAction("Venues");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteVenue(int venueId)
        {
            if (_venueService.DeleteVenue(venueId, out string error))
                TempData["SuccessMessage"] = "Test center deactivated/deleted successfully.";
            else
                TempData["ErrorMessage"] = error;

            return RedirectToAction("Venues");
        }

        [HttpGet]
        public IActionResult Schedules()
        {
            var model = new AdminSchedulesViewModel
            {
                Schedules = _scheduleService.GetAllSchedules(upcomingOnly: false),
                Exams = _examService.GetAllExams(activeOnly: true),
                Venues = _venueService.GetAllVenues(activeOnly: true)
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SaveSchedule(int scheduleId, int examId, int venueId, DateTime examDate, string startTime, string endTime, int maxSeats, string assignedProctor, string status)
        {
            if (!TimeSpan.TryParse(startTime, out TimeSpan start) || !TimeSpan.TryParse(endTime, out TimeSpan end))
            {
                TempData["ErrorMessage"] = "Invalid start or end time format.";
                return RedirectToAction("Schedules");
            }

            var schedule = new ExamSchedule
            {
                ScheduleId = scheduleId,
                ExamId = examId,
                VenueId = venueId,
                ExamDate = examDate,
                StartTime = start,
                EndTime = end,
                MaxSeats = maxSeats,
                AssignedProctor = assignedProctor,
                Status = string.IsNullOrWhiteSpace(status) ? "Scheduled" : status
            };

            bool ok = scheduleId > 0
                ? _scheduleService.UpdateSchedule(schedule, out string error)
                : _scheduleService.CreateSchedule(schedule, out error);

            if (ok)
                TempData["SuccessMessage"] = scheduleId > 0 ? "Exam schedule updated." : "New exam session scheduled.";
            else
                TempData["ErrorMessage"] = error;

            return RedirectToAction("Schedules");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteSchedule(int scheduleId)
        {
            if (_scheduleService.DeleteSchedule(scheduleId, out string error))
                TempData["SuccessMessage"] = "Schedule cancelled/deleted.";
            else
                TempData["ErrorMessage"] = error;

            return RedirectToAction("Schedules");
        }

        [HttpGet]
        public IActionResult Reports(DateTime? startDate, DateTime? endDate, string reportType = "daily")
        {
            DateTime sDate = startDate ?? DateTime.Today.AddDays(-30);
            DateTime eDate = endDate ?? DateTime.Today.AddDays(30);

            DataTable dt = reportType switch
            {
                "fees" => _reportService.GetFeeCollectionsReport(sDate, eDate),
                "occupancy" => _reportService.GetVenueOccupancyReport(sDate, eDate),
                _ => _reportService.GetDailyRegistrationsReport(sDate, eDate)
            };

            return View(new AdminReportsViewModel
            {
                StartDate = sDate,
                EndDate = eDate,
                ReportType = reportType,
                ReportTable = dt
            });
        }

        [HttpGet]
        public IActionResult ExportReportCsv(DateTime? startDate, DateTime? endDate, string reportType = "daily")
        {
            DateTime sDate = startDate ?? DateTime.Today.AddDays(-30);
            DateTime eDate = endDate ?? DateTime.Today.AddDays(30);

            DataTable dt = reportType switch
            {
                "fees" => _reportService.GetFeeCollectionsReport(sDate, eDate),
                "occupancy" => _reportService.GetVenueOccupancyReport(sDate, eDate),
                _ => _reportService.GetDailyRegistrationsReport(sDate, eDate)
            };

            var sb = new StringBuilder();
            for (int c = 0; c < dt.Columns.Count; c++)
            {
                sb.Append($"\"{dt.Columns[c].ColumnName}\"");
                if (c < dt.Columns.Count - 1) sb.Append(",");
            }
            sb.AppendLine();

            foreach (DataRow row in dt.Rows)
            {
                for (int c = 0; c < dt.Columns.Count; c++)
                {
                    string val = row[c]?.ToString()?.Replace("\"", "\"\"") ?? "";
                    sb.Append($"\"{val}\"");
                    if (c < dt.Columns.Count - 1) sb.Append(",");
                }
                sb.AppendLine();
            }

            string fileName = $"ExamSystem_{reportType}_Report_{DateTime.Now:yyyyMMdd_HHmm}.csv";
            return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", fileName);
        }

        [Authorize(Roles = "System Administrator")]
        [HttpGet]
        public IActionResult Users()
        {
            var model = new AdminUsersViewModel
            {
                Users = _authService.GetAllUsers(),
                Roles = _authService.GetAllRoles()
            };
            return View(model);
        }

        [Authorize(Roles = "System Administrator")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateUser(User user, string password)
        {
            if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
            {
                TempData["ErrorMessage"] = "Password must be at least 6 characters long.";
                return RedirectToAction("Users");
            }

            if (_authService.CreateUserByAdmin(user, password, out string error))
                TempData["SuccessMessage"] = $"User '{user.Email}' created successfully.";
            else
                TempData["ErrorMessage"] = error;

            return RedirectToAction("Users");
        }

        [Authorize(Roles = "System Administrator")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ToggleUserActive(int userId, bool isActive)
        {
            if (_authService.ToggleUserActive(userId, isActive, out string error))
                TempData["SuccessMessage"] = $"User account {(isActive ? "activated" : "deactivated")}.";
            else
                TempData["ErrorMessage"] = error;

            return RedirectToAction("Users");
        }

        [Authorize(Roles = "System Administrator")]
        [HttpGet]
        public IActionResult AuditLogs(string actionFilter, int limit = 100)
        {
            return View(new AdminAuditLogsViewModel
            {
                ActionFilter = actionFilter,
                Limit = limit,
                Logs = AuditService.GetAuditLogs(null, actionFilter, limit)
            });
        }
    }
}
