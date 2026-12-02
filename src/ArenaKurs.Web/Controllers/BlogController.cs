using System.Linq;
using System.Threading.Tasks;
using ArenaKurs.Core.Enums;
using ArenaKurs.Data.Context;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ArenaKurs.Web.Controllers
{
    public class BlogController : Controller
    {
        private readonly AppDbContext _context;

        public BlogController(AppDbContext context)
        {
            _context = context;
        }

        [Route("Blog")]
        public async Task<IActionResult> Index()
        {
            var articles = await _context.Articles
                .AsNoTracking()
                .Include(a => a.Author)
                .Where(a => a.IsActive && a.IsPublished && a.Type == ArticleType.CounselingAndBlog)
                .OrderByDescending(a => a.PublishedAt)
                .ToListAsync();

            return View(articles);
        }

        [Route("Blog/{slug}")]
        public async Task<IActionResult> Detail(string slug)
        {
            var article = await _context.Articles
                .Include(a => a.Author)
                .FirstOrDefaultAsync(a => a.Slug == slug && a.IsActive && a.IsPublished && a.Type == ArticleType.CounselingAndBlog);

            if (article == null)
            {
                return NotFound();
            }

            // Increment view count
            article.ViewCount++;
            await _context.SaveChangesAsync();

            var relatedArticles = await _context.Articles
                .Where(a => a.Id != article.Id && a.IsActive && a.IsPublished && a.Type == ArticleType.CounselingAndBlog)
                .OrderByDescending(a => a.PublishedAt)
                .Take(3)
                .ToListAsync();

            ViewBag.RelatedArticles = relatedArticles;
            return View(article);
        }
    }
}
