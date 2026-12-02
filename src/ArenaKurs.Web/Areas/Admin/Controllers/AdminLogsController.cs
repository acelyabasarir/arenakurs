using System.Linq;
using System.Threading.Tasks;
using ArenaKurs.Data.Context;
using ArenaKurs.Web.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ArenaKurs.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize]
    [AuthorizePermission("AdminLogs")]
    public class AdminLogsController : Controller
    {
        private readonly AppDbContext _context;

        public AdminLogsController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? moduleName, string? search)
        {
            var query = _context.AdminLogs
                .Include(l => l.User)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(moduleName))
            {
                query = query.Where(l => l.ModuleName == moduleName);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                query = query.Where(l => (l.Details != null && l.Details.ToLower().Contains(s)) || 
                                         l.Action.ToLower().Contains(s) || 
                                         (l.User != null && l.User.Username.ToLower().Contains(s)));
            }

            var logs = await query.OrderByDescending(l => l.CreatedAt).Take(200).ToListAsync();

            ViewBag.SelectedModule = moduleName;
            ViewBag.Search = search;
            ViewBag.Modules = await _context.AdminLogs.Select(l => l.ModuleName).Distinct().ToListAsync();

            return View(logs);
        }
    }
}
