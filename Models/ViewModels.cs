using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Data;

namespace OnlineExamsSystem.Models
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress]
        public string Email { get; set; }

        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        public bool DbConnected { get; set; }
        public string DbStatusMessage { get; set; }
    }

    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Full legal name is required.")]
        [Display(Name = "Full Legal Name")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress]
        [Display(Name = "Email Address")]
        public string Email { get; set; }

        [Display(Name = "Phone Number")]
        public string PhoneNumber { get; set; }

        [Display(Name = "Educational Background")]
        public string EducationalBackground { get; set; }

        [Display(Name = "Professional Credentials")]
        public string ProfessionalCredentials { get; set; }

        [Required(ErrorMessage = "Password is required.")]
        [MinLength(6, ErrorMessage = "Password must be at least 6 characters.")]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        [Required(ErrorMessage = "Please confirm your password.")]
        [Compare("Password", ErrorMessage = "Password and confirmation do not match.")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm Password")]
        public string ConfirmPassword { get; set; }
    }

    public class VerifyEmailViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Display(Name = "6-Digit Verification Code")]
        public string Code { get; set; }
    }

    public class ForgotPasswordViewModel
    {
        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress]
        public string Email { get; set; }

        public bool OtpSent { get; set; }

        [Display(Name = "6-Digit OTP Code")]
        public string Otp { get; set; }

        [DataType(DataType.Password)]
        [Display(Name = "New Password")]
        public string NewPassword { get; set; }

        [DataType(DataType.Password)]
        [Display(Name = "Confirm New Password")]
        public string ConfirmNewPassword { get; set; }
    }

    public class CandidateDashboardViewModel
    {
        public string CandidateName { get; set; }
        public int UpcomingCount { get; set; }
        public int ClearedCount { get; set; }
        public int PendingCount { get; set; }
        public int CompletedCount { get; set; }
        public Booking NextExam { get; set; }
        public List<Booking> RecentBookings { get; set; } = new();
    }

    public class ExamCatalogViewModel
    {
        public string Keyword { get; set; }
        public int? CategoryId { get; set; }
        public string CertificationLevel { get; set; }
        public string Discipline { get; set; }
        public List<ExamCategory> Categories { get; set; } = new();
        public List<string> Disciplines { get; set; } = new();
        public List<Exam> Exams { get; set; } = new();
    }

    public class BookingWizardViewModel
    {
        public int SelectedExamId { get; set; }
        public int SelectedVenueId { get; set; }
        public DateTime FromDate { get; set; } = DateTime.Today;
        public List<Exam> Exams { get; set; } = new();
        public List<Venue> Venues { get; set; } = new();
        public Exam SelectedExam { get; set; }
        public List<ExamSchedule> AvailableSlots { get; set; } = new();
    }

    public class RescheduleViewModel
    {
        public Booking Booking { get; set; }
        public List<ExamSchedule> AvailableSchedules { get; set; } = new();
        public int NewScheduleId { get; set; }
    }

    public class ProfileViewModel
    {
        public User User { get; set; }
        public string FullName { get; set; }
        public string PhoneNumber { get; set; }
        public string EducationalBackground { get; set; }
        public string ProfessionalCredentials { get; set; }
    }

    public class AdminDashboardViewModel
    {
        public DashboardStats Stats { get; set; } = new();
        public List<Booking> PendingBookings { get; set; } = new();
    }

    public class PaymentOversightViewModel
    {
        public int? VenueId { get; set; }
        public DateTime? ExamDate { get; set; }
        public string StatusFilter { get; set; } = "Pending Payment";
        public List<Venue> Venues { get; set; } = new();
        public List<Booking> Bookings { get; set; } = new();
        public List<Payment> PaymentHistory { get; set; } = new();
    }

    public class AdminReportsViewModel
    {
        public DateTime StartDate { get; set; } = DateTime.Today.AddDays(-30);
        public DateTime EndDate { get; set; } = DateTime.Today.AddDays(30);
        public string ReportType { get; set; } = "daily";
        public DataTable ReportTable { get; set; } = new();
    }

    public class AdminSchedulesViewModel
    {
        public List<ExamSchedule> Schedules { get; set; } = new();
        public List<Exam> Exams { get; set; } = new();
        public List<Venue> Venues { get; set; } = new();
    }

    public class AdminExamsViewModel
    {
        public List<Exam> Exams { get; set; } = new();
        public List<ExamCategory> Categories { get; set; } = new();
    }

    public class AdminUsersViewModel
    {
        public List<User> Users { get; set; } = new();
        public List<Role> Roles { get; set; } = new();
    }

    public class AdminAuditLogsViewModel
    {
        public string ActionFilter { get; set; }
        public int Limit { get; set; } = 100;
        public List<AuditLog> Logs { get; set; } = new();
    }
}
