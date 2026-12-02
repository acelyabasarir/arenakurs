using System;
using System.Collections.Generic;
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
    [AuthorizePermission("SiteSettings")]
    public class SiteSettingsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IAdminLogService _logService;

        public SiteSettingsController(AppDbContext context, IAdminLogService logService)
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

        public async Task<IActionResult> Index()
        {
            var settings = await _context.SiteSettings
                .Where(s => s.IsActive)
                .OrderBy(s => s.Category)
                .ThenBy(s => s.Key)
                .ToListAsync();

            return View(settings);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateAll(Dictionary<string, string> settings)
        {
            var allDbSettings = await _context.SiteSettings.ToListAsync();

            foreach (var pair in settings)
            {
                var item = allDbSettings.FirstOrDefault(s => s.Key == pair.Key);
                if (item != null)
                {
                    item.Value = pair.Value ?? string.Empty;
                    item.UpdatedAt = DateTime.UtcNow;
                }
            }

            await _context.SaveChangesAsync();
            await _logService.LogAsync(GetCurrentUserId(), "UpdateSettings", "SiteSettings", "Kurumsal site ayarları güncellendi.");

            TempData["Success"] = "Site ayarları başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }
    }
}
