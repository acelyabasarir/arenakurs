using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using ArenaKurs.Core.Entities;
using ArenaKurs.Core.Enums;
using ArenaKurs.Data.Context;
using ArenaKurs.Web.Models;
using ArenaKurs.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace ArenaKurs.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IScoreCalculationService _scoreService;

        public HomeController(AppDbContext context, IScoreCalculationService scoreService)
        {
            _context = context;
            _scoreService = scoreService;
        }

        public async Task<IActionResult> Index()
        {
            var sliders = await _context.Sliders
                .AsNoTracking()
                .Where(s => s.IsActive)
                .OrderBy(s => s.DisplayOrder)
                .ToListAsync();

            var programs = await _context.CoursePrograms
                .AsNoTracking()
                .Where(p => p.IsActive && p.Category != CourseCategory.DenemeKulubu && p.Slug != "deneme-kulubu")
                .OrderBy(p => p.DisplayOrder)
                .ToListAsync();

            var recentArticles = await _context.Articles
                .AsNoTracking()
                .Include(a => a.Author)
                .Where(a => a.IsActive && a.IsPublished && a.Type == ArticleType.CounselingAndBlog)
                .OrderByDescending(a => a.PublishedAt)
                .Take(3)
                .ToListAsync();

            var activeExam = await _context.ScholarshipExams
                .AsNoTracking()
                .Where(e => e.IsActive && e.IsRegistrationOpen && e.ApplicationDeadline >= DateTime.UtcNow)
                .OrderBy(e => e.ExamDate)
                .FirstOrDefaultAsync();

            var settingsDict = await _context.SiteSettings
                .AsNoTracking()
                .Where(s => s.IsActive)
                .ToDictionaryAsync(s => s.Key, s => s.Value);

            var model = new HomeViewModel
            {
                Sliders = sliders,
                Programs = programs,
                RecentArticles = recentArticles,
                ActiveScholarshipExam = activeExam,
                Settings = settingsDict
            };

            return View(model);
        }

        [Route("Hakkimizda")]
        public async Task<IActionResult> About()
        {
            ViewBag.Settings = await _context.SiteSettings.AsNoTracking().ToDictionaryAsync(s => s.Key, s => s.Value);
            return View();
        }

        [Route("Basarilarimiz")]
        public IActionResult Success()
        {
            return RedirectPermanent("/Programlar");
        }

        [Route("Rehberlik")]
        public IActionResult Guidance()
        {
            return RedirectPermanent("/Blog");
        }

        [HttpGet]
        [Route("Iletisim")]
        public async Task<IActionResult> Contact()
        {
            ViewBag.Settings = await _context.SiteSettings.AsNoTracking().Where(s => s.IsActive).ToDictionaryAsync(s => s.Key, s => s.Value);
            return View(new ContactFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("public-form")]
        [Route("Iletisim")]
        public async Task<IActionResult> Contact(ContactFormViewModel model)
        {
            ViewBag.Settings = await _context.SiteSettings.AsNoTracking().Where(s => s.IsActive).ToDictionaryAsync(s => s.Key, s => s.Value);

            // Honeypot check (silent drop for automated bots)
            if (!string.IsNullOrWhiteSpace(model.Website))
            {
                TempData["ContactSuccess"] = "Mesajınız alınmıştır. Eğitim danışmanlarımız en kısa sürede size dönüş yapacaktır.";
                return RedirectToAction(nameof(Contact));
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var branchPrefix = !string.IsNullOrWhiteSpace(model.PreferredBranch) ? $"[Şube: {model.PreferredBranch.Trim()}] " : string.Empty;
            var subjectPrefix = !string.IsNullOrWhiteSpace(model.Subject) ? $"[Konu: {model.Subject.Trim()}] " : string.Empty;
            var combinedNotes = $"{branchPrefix}{subjectPrefix}{model.Message.Trim()}";
            if (combinedNotes.Length > 500)
                combinedNotes = combinedNotes[..500];

            var request = new CallbackRequest
            {
                FullName = model.FullName.Trim(),
                PhoneNumber = model.PhoneNumber.Trim(),
                Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim(),
                GradeLevel = string.IsNullOrWhiteSpace(model.Subject) ? "Genel Bilgi" : model.Subject.Trim(),
                InterestedProgram = "İletişim Formu",
                PreferredContactTime = string.IsNullOrWhiteSpace(model.PreferredBranch) ? "Belirtilmedi" : model.PreferredBranch.Trim(),
                Notes = combinedNotes,
                CreatedAt = DateTime.UtcNow,
                IsContacted = false,
                IsActive = true
            };

            await _context.CallbackRequests.AddAsync(request);
            await _context.SaveChangesAsync();

            TempData["ContactSuccess"] = "Mesajınız başarıyla kaydedildi. İlgili şube danışmanımız en kısa sürede sizinle iletişime geçecektir.";
            return RedirectToAction(nameof(Contact));
        }

        [HttpGet]
        [Route("PuanHesaplama")]
        public IActionResult ScoreCalculator()
        {
            ViewBag.ScoreConfigJson = _scoreService.GetClientConfigJson();
            return View(new ScoreCalculatorViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("PuanHesaplama")]
        public IActionResult ScoreCalculator(ScoreCalculatorViewModel model)
        {
            ViewBag.ScoreConfigJson = _scoreService.GetClientConfigJson();
            return View(model);
        }

        [Route("KVKK")]
        public IActionResult Kvkk()
        {
            return View();
        }

        [Route("Gizlilik")]
        public IActionResult Privacy()
        {
            return View();
        }

        [Route("CerezPolitikasi")]
        public IActionResult CookiePolicy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
