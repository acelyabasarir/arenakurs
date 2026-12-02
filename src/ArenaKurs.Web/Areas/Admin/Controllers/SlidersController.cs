using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using ArenaKurs.Core.Entities;
using ArenaKurs.Data.Context;
using ArenaKurs.Web.Filters;
using ArenaKurs.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ArenaKurs.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize]
    [AuthorizePermission("Sliders")]
    public class SlidersController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IAdminLogService _logService;
        private readonly IWebHostEnvironment _env;

        public SlidersController(AppDbContext context, IAdminLogService logService, IWebHostEnvironment env)
        {
            _context = context;
            _logService = logService;
            _env = env;
        }

        private int GetCurrentUserId()
        {
            var str = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int.TryParse(str, out var id);
            return id;
        }

        public async Task<IActionResult> Index()
        {
            var list = await _context.Sliders
                .Where(s => !s.IsDeleted)
                .OrderBy(s => s.DisplayOrder)
                .ToListAsync();
            return View(list);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new Slider { DisplayOrder = 1, IsActive = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Slider model, IFormFile? ImageFile, IFormFile? slideImage)
        {
            var uploadedFile = ImageFile ?? slideImage;
            if (uploadedFile != null && uploadedFile.Length > 0)
            {
                var check = await FileUploadSecurityHelper.ValidateImageAsync(uploadedFile, 15 * 1024 * 1024);
                if (!check.IsValid)
                {
                    ModelState.AddModelError("", check.ErrorMessage);
                    return View(model);
                }

                var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "sliders");
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                var fileName = $"{Guid.NewGuid()}{check.Extension}";
                var filePath = Path.Combine(uploadsFolder, fileName);
                await using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await uploadedFile.CopyToAsync(stream);
                }
                model.ImageUrl = $"/uploads/sliders/{fileName}";
            }

            if (string.IsNullOrWhiteSpace(model.Title) || string.IsNullOrWhiteSpace(model.ImageUrl))
            {
                ModelState.AddModelError("", "Slider başlığı ve bir görsel (yüklenen dosya veya görsel URL) zorunludur.");
                return View(model);
            }

            model.CreatedAt = DateTime.UtcNow;
            await _context.Sliders.AddAsync(model);
            await _context.SaveChangesAsync();

            await _logService.LogAsync(GetCurrentUserId(), "Create", "Slider", $"Yeni slider eklendi: {model.Title}");
            TempData["Success"] = "Slider başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var item = await _context.Sliders.FindAsync(id);
            if (item == null || item.IsDeleted) return NotFound();
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Slider model, IFormFile? ImageFile, IFormFile? slideImage)
        {
            var item = await _context.Sliders.FindAsync(model.Id);
            if (item == null || item.IsDeleted) return NotFound();

            var uploadedFile = ImageFile ?? slideImage;
            if (uploadedFile != null && uploadedFile.Length > 0)
            {
                var check = await FileUploadSecurityHelper.ValidateImageAsync(uploadedFile, 15 * 1024 * 1024);
                if (!check.IsValid)
                {
                    ModelState.AddModelError("", check.ErrorMessage);
                    return View(item);
                }

                var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "sliders");
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                var fileName = $"{Guid.NewGuid()}{check.Extension}";
                var filePath = Path.Combine(uploadsFolder, fileName);
                await using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await uploadedFile.CopyToAsync(stream);
                }
                item.ImageUrl = $"/uploads/sliders/{fileName}";
            }
            else if (!string.IsNullOrWhiteSpace(model.ImageUrl))
            {
                item.ImageUrl = model.ImageUrl;
            }

            item.Title = model.Title;
            item.Subtitle = model.Subtitle;
            item.BadgeText = model.BadgeText;
            item.ButtonText = model.ButtonText;
            item.ButtonUrl = model.ButtonUrl;
            item.SecondaryButtonText = model.SecondaryButtonText;
            item.SecondaryButtonUrl = model.SecondaryButtonUrl;
            item.MobileImageUrl = model.MobileImageUrl;
            item.DisplayOrder = model.DisplayOrder;
            item.IsActive = model.IsActive;
            item.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            await _logService.LogAsync(GetCurrentUserId(), "Edit", "Slider", $"Slider güncellendi: {item.Title}");
            TempData["Success"] = "Slider güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.Sliders.FindAsync(id);
            if (item != null)
            {
                item.IsDeleted = true;
                await _context.SaveChangesAsync();
                await _logService.LogAsync(GetCurrentUserId(), "Delete", "Slider", $"Slider silindi: {item.Title}");
                TempData["Success"] = "Slider silindi.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
