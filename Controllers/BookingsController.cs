using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineExamsSystem.Data;
using OnlineExamsSystem.Models;
using OnlineExamsSystem.Services;

namespace OnlineExamsSystem.Controllers
{
    [Authorize]
    public class BookingsController : Controller
    {
        private readonly ExamService _examService;
        private readonly VenueService _venueService;
        private readonly ScheduleService _scheduleService;
        private readonly BookingService _bookingService;
        private readonly PaymentService _paymentService;

        public BookingsController(
            ExamService examService,
            VenueService venueService,
            ScheduleService scheduleService,
            BookingService bookingService,
            PaymentService paymentService)
        {
            _examService = examService;
            _venueService = venueService;
            _scheduleService = scheduleService;
            _bookingService = bookingService;
            _paymentService = paymentService;
        }

        [HttpGet]
        public IActionResult Book(int? examId, int? venueId, DateTime? fromDate)
        {
            var exams = _examService.GetAllExams(activeOnly: true);
            var venues = _venueService.GetAllVenues(activeOnly: true);

            int targetExamId = examId.HasValue && exams.Any(e => e.ExamId == examId.Value)
                ? examId.Value
                : (exams.FirstOrDefault()?.ExamId ?? 0);

            DateTime minDate = (fromDate.HasValue && fromDate.Value.Date >= DateTime.Today)
                ? fromDate.Value.Date
                : DateTime.Today;

            int selectedVenue = venueId ?? 0;

            if (targetExamId > 0)
                _scheduleService.EnsureAvailableSlotsForDate(targetExamId, selectedVenue, minDate);

            var slots = targetExamId > 0
                ? _scheduleService.GetAvailableSchedulesForExam(targetExamId, minDate)
                : new List<ExamSchedule>();

            if (selectedVenue > 0)
                slots = slots.Where(s => s.VenueId == selectedVenue).ToList();

            var model = new BookingWizardViewModel
            {
                SelectedExamId = targetExamId,
                SelectedVenueId = selectedVenue,
                FromDate = minDate,
                Exams = exams,
                Venues = venues,
                SelectedExam = exams.FirstOrDefault(e => e.ExamId == targetExamId),
                AvailableSlots = slots
            };

            return View(model);
        }

        [HttpGet]
        public IActionResult AvailableSlots(int examId, int venueId = 0, DateTime? fromDate = null)
        {
            DateTime minDate = (fromDate.HasValue && fromDate.Value.Date >= DateTime.Today)
                ? fromDate.Value.Date
                : DateTime.Today;

            if (examId > 0)
                _scheduleService.EnsureAvailableSlotsForDate(examId, venueId, minDate);

            var exam = _examService.GetExamById(examId);
            var slots = examId > 0
                ? _scheduleService.GetAvailableSchedulesForExam(examId, minDate)
                : new List<ExamSchedule>();

            if (venueId > 0)
                slots = slots.Where(s => s.VenueId == venueId).ToList();

            return Json(new
            {
                exam = exam == null ? null : new
                {
                    exam.ExamId,
                    exam.ExamCode,
                    exam.Title,
                    exam.CategoryName,
                    exam.CertificationLevel,
                    exam.DurationMinutes,
                    exam.PassingScore,
                    feeFormatted = exam.Fee.ToString("C"),
                    prerequisites = string.IsNullOrWhiteSpace(exam.Prerequisites) ? "None specified" : exam.Prerequisites
                },
                slots = slots.Select(s => new
                {
                    s.ScheduleId,
                    date = s.ExamDate.ToString("yyyy-MM-dd (ddd)"),
                    s.TimeWindow,
                    venue = $"{s.VenueName} ({s.RoomNumber})",
                    city = s.VenueCity,
                    s.AvailableSeats,
                    s.MaxSeats,
                    proctor = s.AssignedProctor ?? "Assigned Staff",
                    summary = $"SELECTED SESSION: {s.ExamDate:yyyy-MM-dd} ({s.TimeWindow}) at {s.VenueName} ({s.RoomNumber}, {s.VenueCity}) - {s.AvailableSeats} Seats Left"
                })
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ConfirmBooking(int scheduleId, string notes)
        {
            bool success = _bookingService.BookExamSlot(
                SessionManager.CurrentUserId,
                scheduleId,
                notes,
                out Booking createdBooking,
                out string error);

            if (success && createdBooking != null)
            {
                TempData["SuccessMessage"] = $"Booking Confirmed! Reference: {createdBooking.BookingReference}. Your status is Pending Payment — complete on-site payment at the test center prior to taking the exam.";
                return RedirectToAction("Ticket", new { reference = createdBooking.BookingReference });
            }

            TempData["ErrorMessage"] = string.IsNullOrWhiteSpace(error) ? "Unable to complete booking." : error;
            return RedirectToAction("Book");
        }

        [HttpGet]
        public IActionResult MyBookings(string filter = "All")
        {
            ViewBag.Filter = filter;
            ViewBag.CutoffHours = DbConfig.RescheduleCutoffHours;
            var bookings = _bookingService.GetCandidateBookings(SessionManager.CurrentUserId, filter);
            return View(bookings);
        }

        [HttpGet]
        public IActionResult Reschedule(int id)
        {
            var booking = _bookingService.GetBookingById(id);
            if (booking == null)
            {
                TempData["ErrorMessage"] = "Booking record not found.";
                return RedirectToAction("MyBookings");
            }

            if (booking.CandidateId != SessionManager.CurrentUserId && !SessionManager.IsAdmin && !SessionManager.IsStaff)
                return RedirectToAction("AccessDenied", "Account");

            var available = _scheduleService.GetAvailableSchedulesForExam(booking.ExamId, DateTime.Today)
                .Where(s => s.ScheduleId != booking.ScheduleId)
                .ToList();

            return View(new RescheduleViewModel
            {
                Booking = booking,
                AvailableSchedules = available
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Reschedule(int bookingId, int newScheduleId)
        {
            if (_bookingService.RescheduleBooking(bookingId, newScheduleId, SessionManager.CurrentUserId, out string error))
            {
                TempData["SuccessMessage"] = "Exam session rescheduled successfully!";
                return RedirectToAction("MyBookings");
            }

            TempData["ErrorMessage"] = error;
            return RedirectToAction("Reschedule", new { id = bookingId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Cancel(int bookingId, string reason)
        {
            if (_bookingService.CancelBooking(bookingId, SessionManager.CurrentUserId, reason, out string error))
            {
                TempData["SuccessMessage"] = "Exam booking has been cancelled and your seat has been released.";
            }
            else
            {
                TempData["ErrorMessage"] = error;
            }
            return RedirectToAction("MyBookings");
        }

        [HttpGet]
        public IActionResult Ticket(string reference)
        {
            if (string.IsNullOrWhiteSpace(reference))
                return RedirectToAction("MyBookings");

            var booking = _bookingService.GetBookingByReference(reference);
            if (booking == null)
            {
                TempData["ErrorMessage"] = "Booking ticket not found.";
                return RedirectToAction("MyBookings");
            }

            if (booking.CandidateId != SessionManager.CurrentUserId && !SessionManager.IsAdmin && !SessionManager.IsStaff)
                return RedirectToAction("AccessDenied", "Account");

            ViewBag.Payment = _paymentService.GetPaymentByBookingId(booking.BookingId);
            return View(booking);
        }
    }
}
