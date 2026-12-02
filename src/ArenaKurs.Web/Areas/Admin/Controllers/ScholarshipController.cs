using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using ArenaKurs.Core.Entities;
using ArenaKurs.Core.Enums;
using ArenaKurs.Data.Context;
using ArenaKurs.Web.Filters;
using ArenaKurs.Web.Models;
using ArenaKurs.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ArenaKurs.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize]
    [AuthorizePermission("Scholarship")]
    public class ScholarshipController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IAdminLogService _logService;

        public ScholarshipController(AppDbContext context, IAdminLogService logService)
        {
            _context = context;
            _logService = logService;
        }

        private int GetCurrentUserId()
        {
            var str = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int.TryParse(str, out var id);
            return id;
        }

        // --- EXAM MANAGEMENT ---

        public async Task<IActionResult> Exams()
        {
            var exams = await _context.ScholarshipExams
                .Include(e => e.Applications)
                .OrderByDescending(e => e.ExamDate)
                .ToListAsync();

            return View(exams);
        }

        [HttpGet]
        public IActionResult CreateExam()
        {
            var exam = new ScholarshipExam
            {
                ExamDate = DateTime.UtcNow.AddDays(30),
                ApplicationDeadline = DateTime.UtcNow.AddDays(25),
                TargetGrades = "4, 5, 6, 7, 8, 9, 10, 11",
                Sessions = "10:00, 13:00, 15:30",
                Venue = "Arena Bursa Nilüfer Kampüsü (Konak Mah. Kuşburnu Sok. No:2)",
                IsRegistrationOpen = true
            };
            return View(exam);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateExam(ScholarshipExam model)
        {
            if (string.IsNullOrWhiteSpace(model.Title))
            {
                ModelState.AddModelError("Title", "Sınav başlığı zorunludur.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (string.IsNullOrWhiteSpace(model.Slug))
            {
                model.Slug = "bursluluk-sinavi-" + DateTime.UtcNow.Ticks;
            }

            model.CreatedAt = DateTime.UtcNow;
            await _context.ScholarshipExams.AddAsync(model);
            await _context.SaveChangesAsync();

            await _logService.LogAsync(GetCurrentUserId(), "CreateExam", "Scholarship", $"Yeni bursluluk sınavı oluşturuldu: {model.Title}");

            TempData["Success"] = "Bursluluk sınavı başarıyla oluşturuldu.";
            return RedirectToAction(nameof(Exams));
        }

        [HttpGet]
        public async Task<IActionResult> EditExam(int id)
        {
            var exam = await _context.ScholarshipExams.FindAsync(id);
            if (exam == null) return NotFound();

            // If RulesAndConditions currently stores legacy quota JSON, migrate it cleanly into SiteSettings first
            if (!ScholarshipQuotaHelper.IsHumanReadableRules(exam.RulesAndConditions))
            {
                var quotas = await ScholarshipQuotaHelper.GetQuotasForExamAsync(_context, exam);
                await ScholarshipQuotaHelper.SaveQuotasForExamAsync(_context, exam, quotas);
            }

            return View(exam);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditExam(ScholarshipExam model)
        {
            if (!ModelState.IsValid) return View(model);

            var exam = await _context.ScholarshipExams.FindAsync(model.Id);
            if (exam == null) return NotFound();

            exam.Title = model.Title;
            exam.Slug = model.Slug;
            exam.ExamDate = model.ExamDate;
            exam.ApplicationDeadline = model.ApplicationDeadline;
            exam.TargetGrades = model.TargetGrades;
            exam.Sessions = model.Sessions;
            exam.Venue = model.Venue;
            exam.Description = model.Description;
            exam.RulesAndConditions = model.RulesAndConditions;
            exam.IsRegistrationOpen = model.IsRegistrationOpen;
            exam.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            await _logService.LogAsync(GetCurrentUserId(), "UpdateExam", "Scholarship", $"Bursluluk sınavı güncellendi: {exam.Title}");

            TempData["Success"] = "Sınav bilgileri başarıyla güncellendi.";
            return RedirectToAction(nameof(Exams));
        }

        // --- GRADE LEVEL & QUOTA MANAGEMENT ---

        [HttpGet]
        public async Task<IActionResult> Quotas(int examId)
        {
            var exam = await _context.ScholarshipExams
                .FirstOrDefaultAsync(e => e.Id == examId && e.IsActive);

            if (exam == null) return NotFound("Bursluluk sınavı bulunamadı.");

            var quotas = await ScholarshipQuotaHelper.GetQuotasForExamAsync(_context, exam);

            ViewBag.Exam = exam;
            return View(quotas);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveQuota(int examId, ScholarshipGradeQuota model)
        {
            var exam = await _context.ScholarshipExams.FindAsync(examId);
            if (exam == null) return NotFound();

            var quotas = await ScholarshipQuotaHelper.GetQuotasForExamAsync(_context, exam);
            var existing = quotas.FirstOrDefault(q => q.Grade == model.Grade);

            if (existing != null)
            {
                existing.GradeName = string.IsNullOrWhiteSpace(model.GradeName) ? existing.GradeName : model.GradeName.Trim();
                existing.Quota = Math.Max(0, model.Quota);
                existing.ExamTime = string.IsNullOrWhiteSpace(model.ExamTime) ? "10:00" : model.ExamTime.Trim();
                existing.SessionName = string.IsNullOrWhiteSpace(model.SessionName) ? $"{existing.ExamTime} Seansı" : model.SessionName.Trim();
                existing.TargetExam = string.IsNullOrWhiteSpace(model.TargetExam) ? "YKS / LGS" : model.TargetExam.Trim();
                existing.IsOpen = model.IsOpen;
            }
            else
            {
                quotas.Add(new ScholarshipGradeQuota
                {
                    Grade = model.Grade,
                    GradeName = string.IsNullOrWhiteSpace(model.GradeName) ? $"{model.Grade}. Sınıf" : model.GradeName.Trim(),
                    Quota = Math.Max(0, model.Quota),
                    ExamTime = string.IsNullOrWhiteSpace(model.ExamTime) ? "10:00" : model.ExamTime.Trim(),
                    SessionName = string.IsNullOrWhiteSpace(model.SessionName) ? $"{model.ExamTime} Seansı" : model.SessionName.Trim(),
                    TargetExam = string.IsNullOrWhiteSpace(model.TargetExam) ? "YKS / LGS" : model.TargetExam.Trim(),
                    IsOpen = true
                });
            }

            await ScholarshipQuotaHelper.SaveQuotasForExamAsync(_context, exam, quotas);
            await _logService.LogAsync(GetCurrentUserId(), "SaveQuota", "Scholarship", $"{exam.Title} için {model.Grade}. Sınıf kontenjanı güncellendi: {model.Quota} kişi");

            TempData["Success"] = "Sınıf seviyesi ve kontenjan bilgisi başarıyla kaydedildi.";
            return RedirectToAction(nameof(Quotas), new { examId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteQuota(int examId, int grade)
        {
            var exam = await _context.ScholarshipExams.FindAsync(examId);
            if (exam == null) return NotFound();

            var quotas = await ScholarshipQuotaHelper.GetQuotasForExamAsync(_context, exam);
            quotas.RemoveAll(q => q.Grade == grade);

            await ScholarshipQuotaHelper.SaveQuotasForExamAsync(_context, exam, quotas);
            await _logService.LogAsync(GetCurrentUserId(), "DeleteQuota", "Scholarship", $"{exam.Title} için {grade}. Sınıf kontenjanı silindi.");

            TempData["Success"] = "Sınıf seviyesi başarıyla silindi.";
            return RedirectToAction(nameof(Quotas), new { examId });
        }

        // --- APPLICATIONS MANAGEMENT ---

        public async Task<IActionResult> Applications(int? examId, int? grade, ApplicationStatus? status, string? search)
        {
            var query = _context.ScholarshipApplications
                .Include(a => a.ScholarshipExam)
                .Where(a => a.IsActive);

            if (examId.HasValue && examId > 0)
                query = query.Where(a => a.ScholarshipExamId == examId.Value);

            if (grade.HasValue && grade > 0)
                query = query.Where(a => a.CurrentGrade == grade.Value);

            if (status.HasValue)
                query = query.Where(a => a.Status == status.Value);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                query = query.Where(a => a.StudentFullName.ToLower().Contains(s) || 
                                         a.ApplicationCode.ToLower().Contains(s) || 
                                         a.TcIdentityNumber.Contains(s) || 
                                         a.ParentPhone.Contains(s));
            }

            var list = await query.OrderByDescending(a => a.CreatedAt).ToListAsync();

            ViewBag.Exams = await _context.ScholarshipExams.OrderByDescending(e => e.ExamDate).ToListAsync();
            ViewBag.SelectedExamId = examId;
            ViewBag.SelectedGrade = grade;
            ViewBag.SelectedStatus = status;
            ViewBag.Search = search;

            return View(list);
        }

        [HttpGet]
        public async Task<IActionResult> EditApplication(int id)
        {
            var app = await _context.ScholarshipApplications
                .Include(a => a.ScholarshipExam)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (app == null) return NotFound();
            return View(app);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditApplication(ScholarshipApplication model)
        {
            var app = await _context.ScholarshipApplications.FindAsync(model.Id);
            if (app == null) return NotFound();

            app.ExamRoomNumber = model.ExamRoomNumber;
            app.ExamDeskNumber = model.ExamDeskNumber;
            app.Status = model.Status;
            app.ExamScore = model.ExamScore;
            app.DiscountRate = model.DiscountRate;
            app.AdminNotes = model.AdminNotes;
            app.SelectedSession = model.SelectedSession;
            app.PreferredBranch = model.PreferredBranch;
            app.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            await _logService.LogAsync(GetCurrentUserId(), "UpdateApplication", "Scholarship", $"Öğrenci başvurusu güncellendi: {app.StudentFullName} ({app.ApplicationCode})");

            TempData["Success"] = "Başvuru ve sınav bilgileri başarıyla güncellendi.";
            return RedirectToAction(nameof(Applications));
        }

        [HttpGet]
        public async Task<IActionResult> ExportCsv(int? examId)
        {
            var query = _context.ScholarshipApplications
                .Include(a => a.ScholarshipExam)
                .Where(a => a.IsActive);

            if (examId.HasValue && examId > 0)
                query = query.Where(a => a.ScholarshipExamId == examId.Value);

            var list = await query.OrderBy(a => a.CurrentGrade).ThenBy(a => a.StudentFullName).ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine("BasvuruKodu;TC;OgrenciAdiSoyadi;Sinif;Okul;VeliAdi;VeliTelefon;VeliEmail;Seans;Sube;Salon;Sira;Durum;Puan;BursOrani;KayitTarihi");

            foreach (var item in list)
            {
                sb.AppendLine($"{item.ApplicationCode};{item.TcIdentityNumber};{item.StudentFullName};{item.CurrentGrade};{item.CurrentSchool};{item.ParentFullName};{item.ParentPhone};{item.ParentEmail};{item.SelectedSession};{item.PreferredBranch};{item.ExamRoomNumber};{item.ExamDeskNumber};{item.Status};{item.ExamScore};{item.DiscountRate};{item.CreatedAt:yyyy-MM-dd HH:mm}");
            }

            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            var fileName = $"Arena-Bursluluk-Basvurulari-{DateTime.UtcNow:yyyyMMdd-HHmm}.csv";

            await _logService.LogAsync(GetCurrentUserId(), "ExportCsv", "Scholarship", "Bursluluk başvuru listesi CSV olarak dışa aktarıldı.");

            return File(bytes, "text/csv; charset=utf-8", fileName);
        }
    }
}
