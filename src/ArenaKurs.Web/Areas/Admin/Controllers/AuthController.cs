using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using ArenaKurs.Core.Security;
using ArenaKurs.Data.Context;
using ArenaKurs.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace ArenaKurs.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class AuthController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IAdminLogService _logService;

        public AuthController(AppDbContext context, IPasswordHasher passwordHasher, IAdminLogService logService)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _logService = logService;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl)
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
            }

            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("auth-login")]
        public async Task<IActionResult> Login(string usernameOrEmail, string password, string? returnUrl)
        {
            if (string.IsNullOrWhiteSpace(usernameOrEmail) || string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "Kullanıcı adı veya şifre boş bırakılamaz.";
                return View();
            }

            var input = usernameOrEmail.Trim().ToLowerInvariant();
            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.IsActive && 
                    (u.Username.ToLower() == input || u.Email.ToLower() == input));

            if (user == null || !_passwordHasher.VerifyPassword(password, user.PasswordHash))
            {
                await _logService.LogAsync(null, "FailedLogin", "Auth", $"Başarısız giriş denemesi: {usernameOrEmail}", HttpContext.Connection.RemoteIpAddress?.ToString());
                ViewBag.Error = "Girdiğiniz kullanıcı bilgileri hatalı veya hesabınız pasif durumda.";
                return View();
            }

            // Create Authentication Claims
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim("FullName", user.FullName),
                new Claim("IsSuperAdmin", user.IsSuperAdmin.ToString()),
                new Claim(ClaimTypes.Role, user.Role?.Name ?? "User")
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            var authProperties = new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
            };

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, authProperties);

            // Update last login
            user.LastLoginAt = DateTime.UtcNow;
            user.LastLoginIp = HttpContext.Connection.RemoteIpAddress?.ToString();
            await _context.SaveChangesAsync();

            await _logService.LogAsync(user.Id, "LoginSuccess", "Auth", $"{user.Username} yönetim paneline giriş yaptı.", user.LastLoginIp);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int.TryParse(userIdStr, out var userId);

            await _logService.LogAsync(userId > 0 ? userId : null, "Logout", "Auth", "Kullanıcı çıkış yaptı.", HttpContext.Connection.RemoteIpAddress?.ToString());
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            return RedirectToAction("Login", "Auth", new { area = "Admin" });
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
