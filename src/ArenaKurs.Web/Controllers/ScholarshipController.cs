using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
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
    public class ScholarshipController : Controller
    {
        private readonly AppDbContext _context;

        public ScholarshipController(AppDbContext context)
        {
            _context = context;
        }

        private async Task<ScholarshipPageViewModel> BuildPageModelAsync(ScholarshipExam? activeExam, ScholarshipApplyInputModel? applyModel = null)
        {
            var quotas = new List<ScholarshipGradeQuota>();
            if (activeExam != null)
            {
                quotas = await ScholarshipQuotaHelper.GetQuotasForExamAsync(_context, activeExam);
            }

            var defaultGrade = quotas.FirstOrDefault(q => q.IsOpen && !q.IsFull)?.Grade
                ?? quotas.FirstOrDefault()?.Grade
                ?? 8;

            var defaultSession = quotas.FirstOrDefault(q => q.Grade == defaultGrade)?.SessionName ?? "1. Seans (10:00)";

            var branches = await _context.SiteSettings
                .AsNoTracking()
                .Where(s => s.IsActive && (s.Key == "BranchEaName" || s.Key == "BranchFenName" || s.Key == "BranchLgsName"))
                .ToDictionaryAsync(s => s.Key, s => s.Value);

            ViewBag.BranchNames = branches;

            return new ScholarshipPageViewModel
            {
                ActiveExam = activeExam,
                GradeQuotas = quotas,
                ApplyModel = applyModel ?? new ScholarshipApplyInputModel
                {
                    ScholarshipExamId = activeExam?.Id ?? 0,
                    CurrentGrade = defaultGrade,
                    SelectedSession = defaultSession,
                    PreferredBranch = branches.GetValueOrDefault("BranchEaName", "Arena Eşit Ağırlık Şubesi")
                }
            };
        }

        [Route("Bursluluk")]
        public async Task<IActionResult> Index()
        {
            var activeExam = await _context.ScholarshipExams
                .AsNoTracking()
                .Where(e => e.IsActive && e.IsRegistrationOpen && e.ApplicationDeadline >= DateTime.UtcNow)
                .OrderBy(e => e.ExamDate)
                .FirstOrDefaultAsync();

            var model = await BuildPageModelAsync(activeExam);
            return View(model);
        }

        [HttpGet]
        [Route("Bursluluk/KontenjanSorgula")]
        public async Task<IActionResult> CheckQuota(int examId, int grade)
        {
            var exam = await _context.ScholarshipExams
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == examId && e.IsActive);

            if (exam == null)
            {
                return Json(new { success = false, message = "Sınav bulunamadı." });
            }

            var quotas = await ScholarshipQuotaHelper.GetQuotasForExamAsync(_context, exam);
            var item = quotas.FirstOrDefault(q => q.Grade == grade);

            if (item == null)
            {
                return Json(new { success = false, message = "Bu sınıf seviyesi için kontenjan tanımı bulunmamaktadır." });
            }

            return Json(new
            {
                success = true,
                grade = item.Grade,
                gradeName = item.GradeName,
                quota = item.Quota,
                registered = item.RegisteredCount,
                remaining = item.RemainingQuota,
                isFull = item.IsFull,
                isOpen = item.IsOpen,
                session = item.SessionName,
                examTime = item.ExamTime
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("public-form")]
        [Route("Bursluluk/Basvur")]
        public async Task<IActionResult> Apply(ScholarshipApplyInputModel model)
        {
            var activeExam = await _context.ScholarshipExams
                .FirstOrDefaultAsync(e => e.Id == model.ScholarshipExamId && e.IsActive && e.IsRegistrationOpen && e.ApplicationDeadline >= DateTime.UtcNow);

            if (activeExam == null)
            {
                TempData["ScholarshipError"] = "Şu anda başvuruya açık aktif bir bursluluk sınavı bulunmamaktadır.";
                return RedirectToAction(nameof(Index));
            }

            // Normalize inputs
            model.StudentFullName = (model.StudentFullName ?? string.Empty).Trim();
            model.TcIdentityNumber = (model.TcIdentityNumber ?? string.Empty).Trim();
            model.ParentFullName = (model.ParentFullName ?? string.Empty).Trim();
            model.ParentPhone = (model.ParentPhone ?? string.Empty).Trim();
            model.CurrentSchool = string.IsNullOrWhiteSpace(model.CurrentSchool) ? null : model.CurrentSchool.Trim();
            model.ParentEmail = string.IsNullOrWhiteSpace(model.ParentEmail) ? null : model.ParentEmail.Trim();

            if (!ModelState.IsValid)
            {
                var pageModel = await BuildPageModelAsync(activeExam, model);
                return View("Index", pageModel);
            }

            // Acquire per-(Exam, Grade) lock to prevent concurrent quota overruns
            var gradeLock = ScholarshipQuotaHelper.GetGradeLock(activeExam.Id, model.CurrentGrade);
            await gradeLock.WaitAsync();

            try
            {
                await using var transaction = await _context.Database.BeginTransactionAsync();

                // Re-verify quotas and counts atomically inside lock + transaction
                var quotas = await ScholarshipQuotaHelper.GetQuotasForExamAsync(_context, activeExam);
                var gradeQuota = quotas.FirstOrDefault(q => q.Grade == model.CurrentGrade);

                if (gradeQuota == null)
                {
                    await transaction.RollbackAsync();
                    TempData["ScholarshipError"] = "Seçilen sınıf seviyesi bu sınav kapsamında bulunmamaktadır.";
                    return RedirectToAction(nameof(Index));
                }

                if (!gradeQuota.IsOpen)
                {
                    await transaction.RollbackAsync();
                    TempData["ScholarshipError"] = $"Seçtiğiniz {gradeQuota.GradeName} için başvurular kapatılmıştır.";
                    return RedirectToAction(nameof(Index));
                }

                // Duplicate TC check (active non-cancelled registration for the same exam)
                var existing = await _context.ScholarshipApplications
                    .FirstOrDefaultAsync(a =>
                        a.ScholarshipExamId == activeExam.Id &&
                        a.TcIdentityNumber == model.TcIdentityNumber &&
                        a.IsActive &&
                        a.Status != ApplicationStatus.Cancelled);

                if (existing != null)
                {
                    await transaction.RollbackAsync();
                    TempData["ScholarshipInfo"] = "Bu T.C. Kimlik Numarası ile bu sınava ait aktif bir başvuru zaten bulunmaktadır. Mevcut giriş belgeniz görüntülendi.";
                    return RedirectToAction(nameof(EntryCard), new { code = existing.ApplicationCode });
                }

                if (gradeQuota.RegisteredCount >= gradeQuota.Quota)
                {
                    await transaction.RollbackAsync();
                    TempData["ScholarshipError"] = $"Seçtiğiniz {gradeQuota.GradeName} için belirlenen {gradeQuota.Quota} kişilik kontenjan dolmuştur. Farklı bir sınıf düzeyi veya bilgi için şubelerimizle iletişime geçebilirsiniz.";
                    return RedirectToAction(nameof(Index));
                }

                var randomSuffix = Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToUpperInvariant();
                var randomCode = $"ARN-{DateTime.UtcNow.Year}-{randomSuffix}";
                var selectedSession = gradeQuota.SessionName; // Enforce authoritative session assigned to grade
                var qrData = $"ARENA-BURSLULUK|KOD:{randomCode}|SEANS:{selectedSession}";

                var application = new ScholarshipApplication
                {
                    ScholarshipExamId = activeExam.Id,
                    ApplicationCode = randomCode,
                    QrCodeData = qrData,
                    StudentFullName = model.StudentFullName,
                    TcIdentityNumber = model.TcIdentityNumber,
                    CurrentGrade = model.CurrentGrade,
                    CurrentSchool = model.CurrentSchool,
                    ParentFullName = model.ParentFullName,
                    ParentPhone = model.ParentPhone,
                    ParentEmail = model.ParentEmail,
                    SelectedSession = selectedSession,
                    PreferredBranch = string.IsNullOrWhiteSpace(model.PreferredBranch) ? "Arena Eşit Ağırlık Şubesi" : model.PreferredBranch.Trim(),
                    Status = ApplicationStatus.Approved,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                };

                await _context.ScholarshipApplications.AddAsync(application);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["ScholarshipSuccess"] = "Bursluluk sınavı başvurunuz başarıyla oluşturuldu. Sınav giriş belgenizi yazdırabilir veya PDF olarak saklayabilirsiniz.";
                return RedirectToAction(nameof(EntryCard), new { code = application.ApplicationCode });
            }
            finally
            {
                gradeLock.Release();
            }
        }

        [Route("Bursluluk/GirisBelgesi/{code}")]
        public async Task<IActionResult> EntryCard(string code)
        {
            if (string.IsNullOrWhiteSpace(code) || code.Length > 40)
            {
                return NotFound("Geçersiz başvuru kodu.");
            }

            var normalizedCode = code.Trim().ToUpperInvariant();
            var application = await _context.ScholarshipApplications
                .AsNoTracking()
                .Include(a => a.ScholarshipExam)
                .FirstOrDefaultAsync(a => a.ApplicationCode.ToUpper() == normalizedCode && a.IsActive && a.Status != ApplicationStatus.Cancelled);

            if (application == null)
            {
                return NotFound("Sınav giriş belgesi bulunamadı.");
            }

            return View(application);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("public-form")]
        [Route("Bursluluk/Sorgula")]
        public async Task<IActionResult> Query(string queryKey)
        {
            var activeExam = await _context.ScholarshipExams
                .AsNoTracking()
                .Where(e => e.IsActive && e.IsRegistrationOpen)
                .OrderBy(e => e.ExamDate)
                .FirstOrDefaultAsync();

            var model = await BuildPageModelAsync(activeExam);
            model.IsQuerySubmitted = true;

            if (string.IsNullOrWhiteSpace(queryKey) || queryKey.Trim().Length > 40)
            {
                model.QueryErrorMessage = "Lütfen geçerli bir 11 haneli T.C. Kimlik Numarası veya Başvuru Kodu giriniz.";
                return View("Index", model);
            }

            var normalized = queryKey.Trim();
            var normalizedUpper = normalized.ToUpperInvariant();

            var application = await _context.ScholarshipApplications
                .AsNoTracking()
                .Include(a => a.ScholarshipExam)
                .FirstOrDefaultAsync(a =>
                    a.IsActive &&
                    a.Status != ApplicationStatus.Cancelled &&
                    (a.ApplicationCode.ToUpper() == normalizedUpper || a.TcIdentityNumber == normalized));

            if (application == null)
            {
                model.QueryErrorMessage = "Girilen bilgilere ait aktif bir bursluluk sınavı başvurusu bulunamadı. Bilgilerinizi kontrol ederek tekrar deneyiniz.";
                return View("Index", model);
            }

            model.QueryResult = application;
            return View("Index", model);
        }
    }
}
