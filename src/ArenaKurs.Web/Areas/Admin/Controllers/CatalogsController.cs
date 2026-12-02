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
    [AuthorizePermission("Catalogs")]
    public class CatalogsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IAdminLogService _logService;

        public CatalogsController(AppDbContext context, IAdminLogService logService)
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
            var list = await _context.Catalogs
                .OrderBy(c => c.DisplayOrder)
                .ToListAsync();
            return View(list);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new Catalog { DisplayOrder = 1, IsActive = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Catalog model)
        {
            if (string.IsNullOrWhiteSpace(model.Title) || string.IsNullOrWhiteSpace(model.PdfFileUrl))
            {
                ModelState.AddModelError("", "Katalog Başlığı ve PDF URL'si zorunludur.");
                return View(model);
            }

            model.CreatedAt = DateTime.UtcNow;
            await _context.Catalogs.AddAsync(model);
            await _context.SaveChangesAsync();

            await _logService.LogAsync(GetCurrentUserId(), "Create", "Catalog", $"Yeni katalog eklendi: {model.Title}");
            TempData["Success"] = "Katalog başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var item = await _context.Catalogs.FindAsync(id);
            if (item == null) return NotFound();
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Catalog model)
        {
            var item = await _context.Catalogs.FindAsync(model.Id);
            if (item == null) return NotFound();

            item.Title = model.Title;
            item.Description = model.Description;
            item.Category = model.Category;
            item.PdfFileUrl = model.PdfFileUrl;
            item.CoverImageUrl = model.CoverImageUrl;
            item.DisplayOrder = model.DisplayOrder;
            item.IsActive = model.IsActive;
            item.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            await _logService.LogAsync(GetCurrentUserId(), "Edit", "Catalog", $"Katalog güncellendi: {item.Title}");
            TempData["Success"] = "Katalog güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.Catalogs.FindAsync(id);
            if (item != null)
            {
                item.IsDeleted = true;
                await _context.SaveChangesAsync();
                await _logService.LogAsync(GetCurrentUserId(), "Delete", "Catalog", $"Katalog silindi: {item.Title}");
                TempData["Success"] = "Katalog silindi.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
