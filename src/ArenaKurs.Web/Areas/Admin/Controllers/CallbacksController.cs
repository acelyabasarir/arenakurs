using System;
using System.IO;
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
    [AuthorizePermission("Callbacks")]
    public class CallbacksController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IAdminLogService _logService;

        public CallbacksController(AppDbContext context, IAdminLogService logService)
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

        public async Task<IActionResult> Index(bool? contacted, string? search)
        {
            var query = _context.CallbackRequests
                .Include(c => c.ContactedByUser)
                .Where(c => c.IsActive);

            if (contacted.HasValue)
            {
                query = query.Where(c => c.IsContacted == contacted.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                query = query.Where(c => c.FullName.ToLower().Contains(s) || c.PhoneNumber.Contains(s));
            }

            var list = await query.OrderBy(c => c.IsContacted).ThenByDescending(c => c.CreatedAt).ToListAsync();

            ViewBag.SelectedContacted = contacted;
            ViewBag.Search = search;

            return View(list);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkContacted(int id, string? adminNotes)
        {
            var item = await _context.CallbackRequests.FindAsync(id);
            if (item == null) return NotFound();

            item.IsContacted = true;
            item.ContactedAt = DateTime.UtcNow;
            item.ContactedByUserId = GetCurrentUserId();
            item.AdminResultNotes = adminNotes;
            item.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            await _logService.LogAsync(item.ContactedByUserId, "MarkContacted", "Callbacks", $"Talep arandı olarak işaretlendi: {item.FullName} ({item.PhoneNumber})");

            TempData["Success"] = "Arama kaydı ve görüşme notu başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.CallbackRequests.FindAsync(id);
            if (item != null)
            {
                item.IsDeleted = true;
                await _context.SaveChangesAsync();
                await _logService.LogAsync(GetCurrentUserId(), "Delete", "Callbacks", $"Talep silindi: {item.FullName}");
                TempData["Success"] = "Kayıt silindi.";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> ExportCsv()
        {
            var list = await _context.CallbackRequests
                .Include(c => c.ContactedByUser)
                .Where(c => c.IsActive)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine("Id;AdSoyad;Telefon;Email;Sinif;IlgilenilenProgram;TercihZamani;Durum;ArayanKisi;GorusmeNotu;TalepTarihi;AramaTarihi");

            foreach (var item in list)
            {
                var status = item.IsContacted ? "Görüşüldü" : "Bekliyor";
                sb.AppendLine($"{item.Id};{item.FullName};{item.PhoneNumber};{item.Email};{item.GradeLevel};{item.InterestedProgram};{item.PreferredContactTime};{status};{item.ContactedByUser?.FullName};{item.AdminResultNotes?.Replace(';', ',')};{item.CreatedAt:yyyy-MM-dd HH:mm};{item.ContactedAt:yyyy-MM-dd HH:mm}");
            }

            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            return File(bytes, "text/csv; charset=utf-8", $"Arena-Sizi-Arayalim-Talepleri-{DateTime.UtcNow:yyyyMMdd}.csv");
        }
    }
}
