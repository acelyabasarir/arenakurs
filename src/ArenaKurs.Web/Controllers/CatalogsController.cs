using System.Linq;
using System.Threading.Tasks;
using ArenaKurs.Data.Context;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ArenaKurs.Web.Controllers
{
    public class CatalogsController : Controller
    {
        private readonly AppDbContext _context;

        public CatalogsController(AppDbContext context)
        {
            _context = context;
        }

        [Route("Kataloglar")]
        public IActionResult Index()
        {
            return RedirectPermanent("/Programlar");
        }

        [Route("Kataloglar/Indir/{id}")]
        public async Task<IActionResult> Download(int id)
        {
            var catalog = await _context.Catalogs.FindAsync(id);
            if (catalog == null || !catalog.IsActive)
            {
                return NotFound();
            }

            catalog.DownloadCount++;
            await _context.SaveChangesAsync();

            return Redirect(catalog.PdfFileUrl);
        }
    }
}
