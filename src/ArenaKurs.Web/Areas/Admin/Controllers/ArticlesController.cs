using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using ArenaKurs.Core.Entities;
using ArenaKurs.Core.Enums;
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
    [AuthorizePermission("Articles")]
    public class ArticlesController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IAdminLogService _logService;
        private readonly IWebHostEnvironment _env;

        public ArticlesController(AppDbContext context, IAdminLogService logService, IWebHostEnvironment env)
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
            var list = await _context.Articles
                .Include(a => a.Author)
                .Where(a => a.Type == ArticleType.CounselingAndBlog)
                .OrderByDescending(a => a.PublishedAt)
                .ToListAsync();

            return View(list);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new Article
            {
                Type = ArticleType.CounselingAndBlog,
                PublishedAt = DateTime.UtcNow,
                ReadingTimeMinutes = 4,
                IsPublished = true,
                IsActive = true
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Article model)
        {
            if (string.IsNullOrWhiteSpace(model.Title))
                ModelState.AddModelError("Title", "Blog başlığı zorunludur.");

            if (!ModelState.IsValid) return View(model);

            if (string.IsNullOrWhiteSpace(model.Slug))
                model.Slug = model.Title.ToLowerInvariant().Replace(" ", "-").Replace("ç", "c").Replace("ğ", "g").Replace("ı", "i").Replace("ö", "o").Replace("ş", "s").Replace("ü", "u");

            model.Type = ArticleType.CounselingAndBlog;
            model.AuthorId = GetCurrentUserId();
            model.CreatedAt = DateTime.UtcNow;

            await _context.Articles.AddAsync(model);
            await _context.SaveChangesAsync();

            await _logService.LogAsync(model.AuthorId, "CreateBlog", "Articles", $"Yeni rehberlik yazısı eklendi: {model.Title}");
            TempData["Success"] = "Rehberlik blog yazısı yayımlandı.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var item = await _context.Articles
                .FirstOrDefaultAsync(a => a.Id == id && a.Type == ArticleType.CounselingAndBlog);

            if (item == null) return NotFound();
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Article model, IFormFile? ImageFile)
        {
            if (!ModelState.IsValid) return View(model);

            var item = await _context.Articles
                .FirstOrDefaultAsync(a => a.Id == model.Id && a.Type == ArticleType.CounselingAndBlog);

            if (item == null) return NotFound();

            if (ImageFile != null && ImageFile.Length > 0)
            {
                var check = await FileUploadSecurityHelper.ValidateImageAsync(ImageFile, 10 * 1024 * 1024);
                if (!check.IsValid)
                {
                    ModelState.AddModelError("ImageFile", check.ErrorMessage);
                    return View(model);
                }

                var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "articles");
                if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);
                var fileName = $"{Guid.NewGuid()}{check.Extension}";
                var filePath = Path.Combine(uploadsFolder, fileName);
                await using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await ImageFile.CopyToAsync(stream);
                }
                item.FeaturedImageUrl = $"/uploads/articles/{fileName}";
            }
            else if (!string.IsNullOrWhiteSpace(model.FeaturedImageUrl))
            {
                item.FeaturedImageUrl = model.FeaturedImageUrl;
            }

            item.Title = model.Title;
            item.Slug = model.Slug;
            item.Category = model.Category;
            item.Summary = model.Summary;
            item.Content = model.Content;
            item.ReadingTimeMinutes = model.ReadingTimeMinutes;
            item.PublishedAt = model.PublishedAt;
            item.IsPublished = model.IsPublished;
            item.IsFeatured = model.IsFeatured;
            item.IsActive = model.IsActive;
            item.MetaTitle = model.MetaTitle;
            item.MetaDescription = model.MetaDescription;
            item.MetaKeywords = model.MetaKeywords;
            item.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            await _logService.LogAsync(GetCurrentUserId(), "EditBlog", "Articles", $"Rehberlik yazısı güncellendi: {item.Title}");
            TempData["Success"] = "Rehberlik yazısı güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.Articles.FindAsync(id);
            if (item != null)
            {
                item.IsDeleted = true;
                item.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                await _logService.LogAsync(GetCurrentUserId(), "DeleteBlog", "Articles", $"Rehberlik yazısı silindi: {item.Title}");
                TempData["Success"] = "Rehberlik yazısı silindi.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
