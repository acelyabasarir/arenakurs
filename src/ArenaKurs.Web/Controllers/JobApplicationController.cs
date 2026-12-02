using System;
using System.IO;
using System.Threading.Tasks;
using ArenaKurs.Core.Entities;
using ArenaKurs.Data.Context;
using ArenaKurs.Web.Models;
using ArenaKurs.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ArenaKurs.Web.Controllers
{
    [Route("InsanKaynaklari")]
    public class JobApplicationController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;

        public JobApplicationController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        [HttpGet("")]
        public IActionResult Index()
        {
            return View(new JobApplicationInputModel());
        }

        [HttpPost("")]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("public-form")]
        public async Task<IActionResult> Index(JobApplicationInputModel model, IFormFile? cvFile)
        {
            // Honeypot anti-spam
            if (!string.IsNullOrWhiteSpace(model.Website))
            {
                TempData["JobSuccess"] = "Başvurunuz başarıyla alınmıştır.";
                return RedirectToAction(nameof(Index));
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Disallow reserved discriminator value
            if (string.Equals(model.EducationLevel.Trim(), "Mezunlar Derneği", StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError("EducationLevel", "Geçersiz öğrenim durumu seçimi.");
                return View(model);
            }

            var fileCheck = await FileUploadSecurityHelper.ValidateResumeAsync(cvFile, 10 * 1024 * 1024);
            if (!fileCheck.IsValid)
            {
                ModelState.AddModelError("cvFile", fileCheck.ErrorMessage);
                return View(model);
            }

            var resumesFolder = Path.Combine(_env.WebRootPath, "uploads", "resumes");
            if (!Directory.Exists(resumesFolder))
            {
                Directory.CreateDirectory(resumesFolder);
            }

            var fileName = $"cv_{DateTime.UtcNow:yyyyMMddHHmmss}_{Guid.NewGuid():N}{fileCheck.Extension}";
            var filePath = Path.Combine(resumesFolder, fileName);
            await using (var stream = new FileStream(filePath, FileMode.CreateNew))
            {
                await cvFile!.CopyToAsync(stream);
            }

            var entity = new JobApplication
            {
                FullName = model.FullName.Trim(),
                Email = model.Email.Trim(),
                PhoneNumber = model.PhoneNumber.Trim(),
                Position = model.Position.Trim(),
                PreferredBranch = model.PreferredBranch.Trim(),
                ExperienceYears = model.ExperienceYears.Trim(),
                EducationLevel = model.EducationLevel.Trim(),
                GraduationSchool = model.GraduationSchool.Trim(),
                CoverLetter = string.IsNullOrWhiteSpace(model.CoverLetter) ? null : model.CoverLetter.Trim(),
                CvFilePath = $"/uploads/resumes/{fileName}",
                KvkkConsent = true,
                Status = "Yeni",
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            await _context.JobApplications.AddAsync(entity);
            await _context.SaveChangesAsync();

            TempData["JobSuccess"] = "İş başvurunuz ve özgeçmişiniz başarıyla alınmıştır. İnsan Kaynakları birimimiz uygun pozisyon değerlendirmesinde sizinle iletişime geçecektir.";
            return RedirectToAction(nameof(Index));
        }
    }
}
