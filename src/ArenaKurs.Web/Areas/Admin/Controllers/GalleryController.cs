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
    [AuthorizePermission("Gallery")]
    public class GalleryController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IAdminLogService _logService;
        private readonly IWebHostEnvironment _env;

        public GalleryController(AppDbContext context, IAdminLogService logService, IWebHostEnvironment env)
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

        public async Task<IActionResult> Index(string? category)
        {
            var query = _context.GalleryPhotos.AsQueryable();
            if (!string.IsNullOrEmpty(category))
            {
                query = query.Where(g => g.Category == category);
                ViewBag.SelectedCategory = category;
            }

            var photos = await query
                .OrderBy(g => g.DisplayOrder)
                .ThenByDescending(g => g.CreatedAt)
                .ToListAsync();

            ViewBag.Categories = await _context.GalleryPhotos
                .Select(g => g.Category)
                .Distinct()
                .ToListAsync();

            return View(photos);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new GalleryPhoto
            {
                Category = "Sınıflar & Derslikler",
                Branch = "Her İki Şube",
                DisplayOrder = 1,
                IsActive = true
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(GalleryPhoto model, IFormFile? imageFile, IFormFile[]? multipleFiles)
        {
            var allowedExts = new[] { ".jpg", ".jpeg", ".png", ".webp", ".svg", ".gif" };
            var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "gallery");
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            // If multiple files are uploaded at once
            if (multipleFiles != null && multipleFiles.Length > 0)
            {
                int order = model.DisplayOrder;
                foreach (var file in multipleFiles)
                {
                    if (file.Length > 0)
                    {
                        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                        if (!allowedExts.Contains(ext) || file.Length > 10 * 1024 * 1024)
                        {
                            continue; // skip invalid or oversized files
                        }

                        var fileName = $"{Guid.NewGuid()}{ext}";
                        var filePath = Path.Combine(uploadsFolder, fileName);
                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await file.CopyToAsync(stream);
                        }

                        var photo = new GalleryPhoto
                        {
                            Title = string.IsNullOrWhiteSpace(model.Title) ? Path.GetFileNameWithoutExtension(file.FileName) : model.Title,
                            ImageUrl = $"/uploads/gallery/{fileName}",
                            Category = model.Category,
                            Branch = model.Branch ?? "Her İki Şube",
                            Description = model.Description,
                            DisplayOrder = order++,
                            IsActive = true,
                            CreatedAt = DateTime.UtcNow
                        };
                        await _context.GalleryPhotos.AddAsync(photo);
                    }
                }
                await _context.SaveChangesAsync();
                await _logService.LogAsync(GetCurrentUserId(), "Create", "Gallery", $"{multipleFiles.Length} adet galeri fotoğrafı yüklendi.");
                TempData["Success"] = $"{multipleFiles.Length} adet fotoğraf başarıyla eklendi.";
                return RedirectToAction(nameof(Index));
            }

            // Single file upload
            if (imageFile != null && imageFile.Length > 0)
            {
                var ext = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
                if (!allowedExts.Contains(ext))
                {
                    ModelState.AddModelError("", "Yalnızca geçerli bir görsel dosyası (.jpg, .jpeg, .png, .webp, .svg) yükleyebilirsiniz.");
                    return View(model);
                }
                if (imageFile.Length > 10 * 1024 * 1024)
                {
                    ModelState.AddModelError("", "Görsel dosyası boyutu maksimum 10 MB olabilir.");
                    return View(model);
                }

                var fileName = $"{Guid.NewGuid()}{ext}";
                var filePath = Path.Combine(uploadsFolder, fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await imageFile.CopyToAsync(stream);
                }
                model.ImageUrl = $"/uploads/gallery/{fileName}";
            }

            if (string.IsNullOrWhiteSpace(model.Title))
            {
                ModelState.AddModelError("", "Fotoğraf Başlığı zorunludur.");
                return View(model);
            }

            if (string.IsNullOrWhiteSpace(model.ImageUrl))
            {
                ModelState.AddModelError("", "Lütfen bir görsel dosyası seçin veya görsel URL'si girin.");
                return View(model);
            }

            model.CreatedAt = DateTime.UtcNow;
            await _context.GalleryPhotos.AddAsync(model);
            await _context.SaveChangesAsync();

            await _logService.LogAsync(GetCurrentUserId(), "Create", "Gallery", $"Yeni galeri fotoğrafı eklendi: {model.Title}");
            TempData["Success"] = "Fotoğraf başarıyla galeriye eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var item = await _context.GalleryPhotos.FindAsync(id);
            if (item == null) return NotFound();
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(GalleryPhoto model, IFormFile? ImageFile, IFormFile? imageFile)
        {
            var item = await _context.GalleryPhotos.FindAsync(model.Id);
            if (item == null) return NotFound();

            var uploadedFile = ImageFile ?? imageFile;
            if (uploadedFile != null && uploadedFile.Length > 0)
            {
                var allowedExts = new[] { ".jpg", ".jpeg", ".png", ".webp", ".svg", ".gif" };
                var ext = Path.GetExtension(uploadedFile.FileName).ToLowerInvariant();
                if (!allowedExts.Contains(ext))
                {
                    ModelState.AddModelError("", "Yalnızca geçerli bir görsel dosyası (.jpg, .jpeg, .png, .webp, .svg) yükleyebilirsiniz.");
                    return View(model);
                }
                if (uploadedFile.Length > 10 * 1024 * 1024)
                {
                    ModelState.AddModelError("", "Görsel dosyası boyutu maksimum 10 MB olabilir.");
                    return View(model);
                }

                var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "gallery");
                if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                var fileName = $"{Guid.NewGuid()}{ext}";
                var filePath = Path.Combine(uploadsFolder, fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await uploadedFile.CopyToAsync(stream);
                }
                item.ImageUrl = $"/uploads/gallery/{fileName}";
            }
            else if (!string.IsNullOrWhiteSpace(model.ImageUrl))
            {
                item.ImageUrl = model.ImageUrl;
            }

            item.Title = model.Title;
            item.Category = model.Category;
            item.Branch = model.Branch ?? "Her İki Şube";
            item.Description = model.Description;
            item.DisplayOrder = model.DisplayOrder;
            item.IsFeatured = model.IsFeatured;
            item.IsActive = model.IsActive;
            item.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            await _logService.LogAsync(GetCurrentUserId(), "Edit", "Gallery", $"Galeri fotoğrafı güncellendi: {item.Title}");
            TempData["Success"] = "Fotoğraf başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.GalleryPhotos.FindAsync(id);
            if (item != null)
            {
                item.IsDeleted = true;
                item.IsActive = false;
                item.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                await _logService.LogAsync(GetCurrentUserId(), "Delete", "Gallery", $"Galeri fotoğrafı silindi: {item.Title}");
                TempData["Success"] = "Fotoğraf galeriden kaldırıldı.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
