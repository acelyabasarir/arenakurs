using System;
using System.Threading.Tasks;
using ArenaKurs.Core.Entities;
using ArenaKurs.Data.Context;
using ArenaKurs.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ArenaKurs.Web.Controllers
{
    [Route("MezunlarDernegi")]
    public class AlumniController : Controller
    {
        private readonly AppDbContext _context;

        public AlumniController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("")]
        public IActionResult Index()
        {
            return View(new AlumniApplicationInputModel());
        }

        [HttpPost("")]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("public-form")]
        public async Task<IActionResult> Index(AlumniApplicationInputModel model)
        {
            // Honeypot check
            if (!string.IsNullOrWhiteSpace(model.Website))
            {
                TempData["AlumniSuccess"] = "Mezunlar topluluğu kaydınız alınmıştır.";
                return RedirectToAction(nameof(Index));
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var entity = new JobApplication
            {
                FullName = model.FullName.Trim(),
                Email = model.Email.Trim(),
                PhoneNumber = model.PhoneNumber.Trim(),
                Position = model.Department.Trim(),
                GraduationSchool = model.University.Trim(),
                ExperienceYears = model.GraduationYear.ToString(),
                EducationLevel = "Mezunlar Derneği",
                PreferredBranch = "Mezunlar Derneği",
                CoverLetter = string.IsNullOrWhiteSpace(model.Message) ? null : model.Message.Trim(),
                KvkkConsent = true,
                Status = "Yeni",
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            await _context.JobApplications.AddAsync(entity);
            await _context.SaveChangesAsync();

            TempData["AlumniSuccess"] = "Arena Kurs Mezunlar Derneği üyelik başvurunuz başarıyla alınmıştır. İletişim bilgileriniz doğrultusunda sizinle bağlantı kurulacaktır.";
            return RedirectToAction(nameof(Index));
        }
    }
}
