using System.Linq;
using System.Threading.Tasks;
using ArenaKurs.Core.Enums;
using ArenaKurs.Data.Context;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ArenaKurs.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly AppDbContext _context;

        public DashboardController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.TotalScholarshipApps = await _context.ScholarshipApplications.CountAsync(a => a.IsActive && a.Status != ApplicationStatus.Cancelled);
            ViewBag.PendingCallbacks = await _context.CallbackRequests.CountAsync(c => !c.IsContacted && c.IsActive);
            ViewBag.TotalPrograms = await _context.CoursePrograms.CountAsync(p => p.IsActive);
            ViewBag.TotalArticles = await _context.Articles.CountAsync(a => a.IsActive && a.IsPublished && a.Type == ArticleType.CounselingAndBlog);
            ViewBag.TotalJobApps = await _context.JobApplications.CountAsync(j => j.IsActive && j.EducationLevel != "Mezunlar Derneği");
            ViewBag.TotalAlumniApps = await _context.JobApplications.CountAsync(j => j.IsActive && j.EducationLevel == "Mezunlar Derneği");

            var pendingCallbacks = await _context.CallbackRequests
                .Where(c => c.IsActive && !c.IsContacted)
                .OrderByDescending(c => c.CreatedAt)
                .Take(5)
                .ToListAsync();

            var recentScholarships = await _context.ScholarshipApplications
                .Include(a => a.ScholarshipExam)
                .Where(a => a.IsActive)
                .OrderByDescending(a => a.CreatedAt)
                .Take(6)
                .ToListAsync();

            var recentLogs = await _context.AdminLogs
                .Include(l => l.User)
                .OrderByDescending(l => l.CreatedAt)
                .Take(8)
                .ToListAsync();

            ViewBag.PendingCallbacksList = pendingCallbacks;
            ViewBag.RecentScholarshipsList = recentScholarships;
            ViewBag.RecentLogsList = recentLogs;

            return View();
        }
    }
}
