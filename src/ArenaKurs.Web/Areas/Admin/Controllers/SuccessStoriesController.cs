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
    [AuthorizePermission("SuccessStories")]
    public class SuccessStoriesController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IAdminLogService _logService;

        public SuccessStoriesController(AppDbContext context, IAdminLogService logService)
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
            var list = await _context.SuccessStories
                .OrderBy(s => s.DisplayOrder)
                .ToListAsync();
            return View(list);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new SuccessStory { ExamYear = DateTime.UtcNow.Year, DisplayOrder = 1, IsActive = true, IsFeatured = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SuccessStory model)
        {
            if (string.IsNullOrWhiteSpace(model.StudentFullName))
                ModelState.AddModelError("StudentFullName", "Öğrenci adı soyadı zorunludur.");

            if (!ModelState.IsValid) return View(model);

            model.CreatedAt = DateTime.UtcNow;
            await _context.SuccessStories.AddAsync(model);
            await _context.SaveChangesAsync();

            await _logService.LogAsync(GetCurrentUserId(), "Create", "SuccessStory", $"Yeni başarı öyküsü eklendi: {model.StudentFullName} ({model.Ranking})");
            TempData["Success"] = "Derece / Başarı kaydı eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var item = await _context.SuccessStories.FindAsync(id);
            if (item == null) return NotFound();
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(SuccessStory model)
        {
            if (!ModelState.IsValid) return View(model);

            var item = await _context.SuccessStories.FindAsync(model.Id);
            if (item == null) return NotFound();

            item.StudentFullName = model.StudentFullName;
            item.ExamType = model.ExamType;
            item.ExamYear = model.ExamYear;
            item.Ranking = model.Ranking;
            item.Score = model.Score;
            item.SchoolOrUniversity = model.SchoolOrUniversity;
            item.DepartmentOrHighSchool = model.DepartmentOrHighSchool;
            item.Quote = model.Quote;
            item.PhotoUrl = model.PhotoUrl;
            item.DisplayOrder = model.DisplayOrder;
            item.IsFeatured = model.IsFeatured;
            item.IsActive = model.IsActive;
            item.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            await _logService.LogAsync(GetCurrentUserId(), "Edit", "SuccessStory", $"Başarı öyküsü güncellendi: {item.StudentFullName}");
            TempData["Success"] = "Başarı kaydı güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.SuccessStories.FindAsync(id);
            if (item != null)
            {
                item.IsDeleted = true;
                item.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                await _logService.LogAsync(GetCurrentUserId(), "Delete", "SuccessStory", $"Başarı öyküsü silindi: {item.StudentFullName}");
                TempData["Success"] = "Başarı kaydı silindi.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
