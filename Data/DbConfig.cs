using System;
using Microsoft.Extensions.Configuration;

namespace OnlineExamsSystem.Data
{
    public static class DbConfig
    {
        private static IConfiguration _configuration;
        private static string _connectionString;

        public static void Configure(IConfiguration configuration)
        {
            _configuration = configuration;
            _connectionString = null;
        }

        public static string ConnectionString
        {
            get
            {
                if (string.IsNullOrEmpty(_connectionString))
                {
                    _connectionString = _configuration?.GetConnectionString("MySqlConn");
                    if (string.IsNullOrWhiteSpace(_connectionString))
                    {
                        _connectionString = "Server=localhost;Port=3306;Database=online_exams_db;Uid=root;Pwd=;AllowUserVariables=True;CharSet=utf8mb4;";
                    }
                }
                return _connectionString;
            }
            set => _connectionString = value;
        }

        public static int RescheduleCutoffHours
        {
            get
            {
                if (int.TryParse(_configuration?["AppSettings:RescheduleCutoffHours"], out int hours))
                    return hours;
                return 24;
            }
        }

        public static string CurrencySymbol
        {
            get
            {
                string val = _configuration?["AppSettings:CurrencySymbol"];
                return string.IsNullOrEmpty(val) ? "$" : val;
            }
        }

        public static string SystemName =>
            _configuration?["AppSettings:SystemName"] ?? "Online Professional Exams Scheduling and Management System";

        public static string DeveloperName =>
            _configuration?["AppSettings:DeveloperName"] ?? "Manzi Herve";

        public static string StudentId =>
            _configuration?["AppSettings:StudentId"] ?? "24605";
    }
}
