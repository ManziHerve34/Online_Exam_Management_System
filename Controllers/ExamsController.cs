using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineExamsSystem.Models;
using OnlineExamsSystem.Services;

namespace OnlineExamsSystem.Controllers
{
    [Authorize]
    public class ExamsController : Controller
    {
        private readonly ExamService _examService;

        public ExamsController(ExamService examService)
        {
            _examService = examService;
        }

        public IActionResult Catalog(string keyword, int? categoryId, string level, string discipline)
        {
            var allActive = _examService.GetAllExams(activeOnly: true);
            var filtered = _examService.SearchAndFilterExams(keyword, categoryId, level, discipline, activeOnly: true);

            var model = new ExamCatalogViewModel
            {
                Keyword = keyword,
                CategoryId = categoryId,
                CertificationLevel = level,
                Discipline = discipline,
                Categories = _examService.GetCategories(),
                Disciplines = allActive.Select(e => e.Discipline).Where(d => !string.IsNullOrWhiteSpace(d)).Distinct().OrderBy(d => d).ToList(),
                Exams = filtered
            };

            return View(model);
        }
    }
}
