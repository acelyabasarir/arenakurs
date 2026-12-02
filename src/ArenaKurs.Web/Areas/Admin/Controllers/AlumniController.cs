using System;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using ArenaKurs.Data.Context;
using ArenaKurs.Web.Filters;
using ArenaKurs.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ArenaKurs.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize]
    [AuthorizePermission("Alumni")]
    public class AlumniController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IAdminLogService _logService;

        public AlumniController(AppDbContext context, IAdminLogService logService)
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

        public async Task<IActionResult> Index(string? status, string? year, string? search)
        {
            var query = _context.JobApplications
                .Where(j => j.IsActive && j.EducationLevel == "Mezunlar Derneği")
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(j => j.Status == status);
                ViewBag.SelectedStatus = status;
            }

            if (!string.IsNullOrWhiteSpace(year))
            {
                query = query.Where(j => j.ExperienceYears == year);
                ViewBag.SelectedYear = year;
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                query = query.Where(j =>
                    j.FullName.ToLower().Contains(s) ||
                    j.GraduationSchool.ToLower().Contains(s) ||
                    j.Position.ToLower().Contains(s) ||
                    j.Email.ToLower().Contains(s) ||
                    j.PhoneNumber.Contains(s));
                ViewBag.Search = search;
            }

            var list = await query
                .OrderByDescending(j => j.CreatedAt)
                .ToListAsync();

            ViewBag.Years = await _context.JobApplications
                .Where(j => j.IsActive && j.EducationLevel == "Mezunlar Derneği")
                .Select(j => j.ExperienceYears)
                .Distinct()
                .OrderByDescending(y => y)
                .ToListAsync();

            return View(list);
        }

        [HttpGet]
        public async Task<IActionResult> Detail(int id)
        {
            var item = await _context.JobApplications
                .FirstOrDefaultAsync(j => j.Id == id && j.IsActive && j.EducationLevel == "Mezunlar Derneği");

            if (item == null) return NotFound();
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizePermission("Alumni", "edit")]
        public async Task<IActionResult> UpdateStatus(int id, string status, string? adminNotes)
        {
            var item = await _context.JobApplications
                .FirstOrDefaultAsync(j => j.Id == id && j.EducationLevel == "Mezunlar Derneği");

            if (item == null) return NotFound();

            var allowedStatuses = new[] { "Yeni", "İncelendi", "Onaylandı", "Arşivlendi" };
            if (!allowedStatuses.Contains(status))
            {
                TempData["Error"] = "Geçersiz başvuru durumu.";
                return RedirectToAction(nameof(Detail), new { id });
            }

            item.Status = status;
            item.AdminNotes = string.IsNullOrWhiteSpace(adminNotes) ? null : adminNotes.Trim();
            item.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            await _logService.LogAsync(GetCurrentUserId(), "Edit", "Alumni", $"Mezunlar Derneği başvurusu güncellendi: {item.FullName} -> {status}");
            TempData["Success"] = "Başvuru durumu ve yönetici notları güncellendi.";
            return RedirectToAction(nameof(Detail), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizePermission("Alumni", "delete")]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.JobApplications
                .FirstOrDefaultAsync(j => j.Id == id && j.EducationLevel == "Mezunlar Derneği");

            if (item != null)
            {
                item.IsDeleted = true;
                item.IsActive = false;
                item.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                await _logService.LogAsync(GetCurrentUserId(), "Delete", "Alumni", $"Mezunlar Derneği kaydı silindi: {item.FullName}");
                TempData["Success"] = "Kayıt silindi.";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> ExportCsv()
        {
            var list = await _context.JobApplications
                .Where(j => j.IsActive && j.EducationLevel == "Mezunlar Derneği")
                .OrderByDescending(j => j.CreatedAt)
                .ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine("Id;AdSoyad;MezuniyetYili;Universite;Bolum;Telefon;Email;Durum;BasvuruTarihi");

            foreach (var item in list)
            {
                sb.AppendLine($"{item.Id};{item.FullName};{item.ExperienceYears};{item.GraduationSchool};{item.Position};{item.PhoneNumber};{item.Email};{item.Status};{item.CreatedAt:yyyy-MM-dd HH:mm}");
            }

            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            return File(bytes, "text/csv; charset=utf-8", $"Arena-Mezunlar-Dernegi-{DateTime.UtcNow:yyyyMMdd}.csv");
        }
    }
}
