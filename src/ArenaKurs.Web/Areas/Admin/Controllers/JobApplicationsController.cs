using System;
using System.Linq;
using System.Security.Claims;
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
    [AuthorizePermission("JobApplications")]
    public class JobApplicationsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IAdminLogService _logService;

        public JobApplicationsController(AppDbContext context, IAdminLogService logService)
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

        public async Task<IActionResult> Index(string? status, string? position)
        {
            var query = _context.JobApplications
                .Where(j => j.IsActive && j.EducationLevel != "Mezunlar Derneği")
                .AsQueryable();

            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(j => j.Status == status);
                ViewBag.SelectedStatus = status;
            }

            if (!string.IsNullOrEmpty(position))
            {
                query = query.Where(j => j.Position == position);
                ViewBag.SelectedPosition = position;
            }

            var list = await query
                .OrderByDescending(j => j.CreatedAt)
                .ToListAsync();

            ViewBag.Positions = await _context.JobApplications
                .Where(j => j.IsActive && j.EducationLevel != "Mezunlar Derneği")
                .Select(j => j.Position)
                .Distinct()
                .ToListAsync();

            return View(list);
        }

        [HttpGet]
        public async Task<IActionResult> Detail(int id)
        {
            var item = await _context.JobApplications.FindAsync(id);
            if (item == null) return NotFound();
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status, string? adminNotes)
        {
            var item = await _context.JobApplications.FindAsync(id);
            if (item == null) return NotFound();

            item.Status = status;
            item.AdminNotes = adminNotes;
            item.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            await _logService.LogAsync(GetCurrentUserId(), "Edit", "JobApplication", $"İş başvurusu durumu güncellendi: {item.FullName} -> {status}");
            TempData["Success"] = "Başvuru durumu ve notlar başarıyla güncellendi.";
            return RedirectToAction(nameof(Detail), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.JobApplications.FindAsync(id);
            if (item != null)
            {
                item.IsDeleted = true;
                item.IsActive = false;
                item.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                await _logService.LogAsync(GetCurrentUserId(), "Delete", "JobApplication", $"İş başvurusu silindi: {item.FullName}");
                TempData["Success"] = "Başvuru kaydı silindi.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
