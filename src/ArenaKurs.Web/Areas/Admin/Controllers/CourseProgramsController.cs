using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using ArenaKurs.Core.Entities;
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
    [AuthorizePermission("CoursePrograms")]
    public class CourseProgramsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IAdminLogService _logService;

        public CourseProgramsController(AppDbContext context, IAdminLogService logService)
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
            var list = await _context.CoursePrograms
                .OrderBy(p => p.DisplayOrder)
                .ToListAsync();
            return View(list);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new CourseProgram { DisplayOrder = 1, IsActive = true, IsFeatured = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CourseProgram model)
        {
            if (string.IsNullOrWhiteSpace(model.Title))
                ModelState.AddModelError("Title", "Program başlığı zorunludur.");

            if (!ModelState.IsValid) return View(model);

            if (string.IsNullOrWhiteSpace(model.Slug))
                model.Slug = model.Title.ToLowerInvariant().Replace(" ", "-").Replace("ç", "c").Replace("ğ", "g").Replace("ı", "i").Replace("ö", "o").Replace("ş", "s").Replace("ü", "u");

            model.CreatedAt = DateTime.UtcNow;
            await _context.CoursePrograms.AddAsync(model);
            await _context.SaveChangesAsync();

            await _logService.LogAsync(GetCurrentUserId(), "Create", "CourseProgram", $"Yeni kurs programı eklendi: {model.Title}");
            TempData["Success"] = "Program başarıyla oluşturuldu.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var item = await _context.CoursePrograms.FindAsync(id);
            if (item == null) return NotFound();
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(CourseProgram model)
        {
            if (!ModelState.IsValid) return View(model);

            var item = await _context.CoursePrograms.FindAsync(model.Id);
            if (item == null) return NotFound();

            item.Title = model.Title;
            item.Slug = model.Slug;
            item.Category = model.Category;
            item.TargetAudience = model.TargetAudience;
            item.WeeklyHours = model.WeeklyHours;
            item.Badge = model.Badge;
            item.ShortDescription = model.ShortDescription;
            item.FullContent = model.FullContent;
            item.Features = model.Features;
            item.IconCssClass = model.IconCssClass;
            item.FeaturedImage = model.FeaturedImage;
            item.DisplayOrder = model.DisplayOrder;
            item.IsFeatured = model.IsFeatured;
            item.IsActive = model.IsActive;
            item.MetaTitle = model.MetaTitle;
            item.MetaDescription = model.MetaDescription;
            item.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            await _logService.LogAsync(GetCurrentUserId(), "Edit", "CourseProgram", $"Program güncellendi: {item.Title}");
            TempData["Success"] = "Program başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.CoursePrograms.FindAsync(id);
            if (item != null)
            {
                item.IsDeleted = true;
                item.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                await _logService.LogAsync(GetCurrentUserId(), "Delete", "CourseProgram", $"Program silindi: {item.Title}");
                TempData["Success"] = "Program silindi.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
