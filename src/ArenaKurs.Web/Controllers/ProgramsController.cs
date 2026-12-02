using System;
using System.Linq;
using System.Threading.Tasks;
using ArenaKurs.Core.Enums;
using ArenaKurs.Data.Context;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ArenaKurs.Web.Controllers
{
    public class ProgramsController : Controller
    {
        private readonly AppDbContext _context;

        public ProgramsController(AppDbContext context)
        {
            _context = context;
        }

        [Route("Programlar")]
        public async Task<IActionResult> Index(CourseCategory? category)
        {
            if (category == CourseCategory.DenemeKulubu)
            {
                return RedirectPermanent("/Programlar");
            }

            var query = _context.CoursePrograms
                .AsNoTracking()
                .Where(p => p.IsActive && p.Category != CourseCategory.DenemeKulubu && p.Slug != "deneme-kulubu");

            if (category.HasValue)
            {
                query = query.Where(p => p.Category == category.Value);
            }

            var programs = await query.OrderBy(p => p.DisplayOrder).ToListAsync();
            ViewBag.SelectedCategory = category;
            return View(programs);
        }

        [Route("Programlar/{slug}")]
        public async Task<IActionResult> Detail(string slug)
        {
            if (string.Equals(slug, "deneme-kulubu", StringComparison.OrdinalIgnoreCase))
            {
                return RedirectPermanent("/Programlar");
            }

            var program = await _context.CoursePrograms
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Slug == slug && p.IsActive);

            if (program == null)
            {
                return NotFound();
            }

            if (program.Category == CourseCategory.DenemeKulubu)
            {
                return RedirectPermanent("/Programlar");
            }

            var otherPrograms = await _context.CoursePrograms
                .AsNoTracking()
                .Where(p => p.Id != program.Id && p.IsActive && p.Category != CourseCategory.DenemeKulubu && p.Slug != "deneme-kulubu")
                .OrderBy(p => p.DisplayOrder)
                .Take(3)
                .ToListAsync();

            var settings = await _context.SiteSettings
                .AsNoTracking()
                .Where(s => s.IsActive)
                .ToDictionaryAsync(s => s.Key, s => s.Value);

            ViewBag.OtherPrograms = otherPrograms;
            ViewBag.Settings = settings;

            return View(program);
        }
    }
}
