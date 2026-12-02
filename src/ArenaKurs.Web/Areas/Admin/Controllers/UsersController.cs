using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using ArenaKurs.Core.Entities;
using ArenaKurs.Core.Security;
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
    [AuthorizePermission("Users")]
    public class UsersController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IAdminLogService _logService;

        public UsersController(AppDbContext context, IPasswordHasher passwordHasher, IAdminLogService logService)
        {
            _context = context;
            _passwordHasher = passwordHasher;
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
            var users = await _context.Users
                .Include(u => u.Role)
                .OrderBy(u => u.Username)
                .ToListAsync();

            return View(users);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            ViewBag.Roles = await _context.Roles.Where(r => r.IsActive).ToListAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(User model, string rawPassword)
        {
            if (string.IsNullOrWhiteSpace(model.Username) || string.IsNullOrWhiteSpace(model.Email) || string.IsNullOrWhiteSpace(rawPassword))
            {
                ModelState.AddModelError("", "Kullanıcı adı, e-posta ve şifre zorunludur.");
            }

            if (await _context.Users.AnyAsync(u => u.Username.ToLower() == model.Username.ToLower()))
            {
                ModelState.AddModelError("Username", "Bu kullanıcı adı zaten kullanılmaktadır.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Roles = await _context.Roles.Where(r => r.IsActive).ToListAsync();
                return View(model);
            }

            model.PasswordHash = _passwordHasher.HashPassword(rawPassword);
            model.CreatedAt = DateTime.UtcNow;

            await _context.Users.AddAsync(model);
            await _context.SaveChangesAsync();

            await _logService.LogAsync(GetCurrentUserId(), "CreateUser", "Users", $"Yeni kullanıcı oluşturuldu: {model.Username} ({model.FullName})");
            TempData["Success"] = "Kullanıcı başarıyla oluşturuldu.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            ViewBag.Roles = await _context.Roles.Where(r => r.IsActive).ToListAsync();
            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(User model, string? newPassword)
        {
            var user = await _context.Users.FindAsync(model.Id);
            if (user == null) return NotFound();

            user.FullName = model.FullName;
            user.Email = model.Email;
            user.PhoneNumber = model.PhoneNumber;
            user.RoleId = model.RoleId;
            user.IsActive = model.IsActive;

            // Only superadmins can toggle superadmin status
            if (User.HasClaim("IsSuperAdmin", "True"))
            {
                user.IsSuperAdmin = model.IsSuperAdmin;
            }

            if (!string.IsNullOrWhiteSpace(newPassword))
            {
                user.PasswordHash = _passwordHasher.HashPassword(newPassword);
            }

            user.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            await _logService.LogAsync(GetCurrentUserId(), "EditUser", "Users", $"Kullanıcı güncellendi: {user.Username}");
            TempData["Success"] = "Kullanıcı başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            if (user.IsSuperAdmin)
            {
                TempData["Error"] = "Süper Admin hesabı silinemez.";
                return RedirectToAction(nameof(Index));
            }

            user.IsDeleted = true;
            user.IsActive = false;
            user.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            await _logService.LogAsync(GetCurrentUserId(), "DeleteUser", "Users", $"Kullanıcı silindi: {user.Username}");
            TempData["Success"] = "Kullanıcı silindi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Roles()
        {
            var roles = await _context.Roles
                .Include(r => r.Permissions)
                .Include(r => r.Users)
                .ToListAsync();

            return View(roles);
        }
    }
}
