using System;
using System.Collections.Generic;
using ArenaKurs.Core.Common;
using ArenaKurs.Core.Enums;

namespace ArenaKurs.Core.Entities
{
    public class Article : BaseEntity
    {
        public string Title { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty; // SEO friendly URL
        public ArticleType Type { get; set; } = ArticleType.NewsAndEvents;
        public string Category { get; set; } = string.Empty; // e.g. "Rehberlik", "Duyuru", "Etkinlik", "LGS Taktikleri"
        public string Summary { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty; // Rich HTML
        public string? FeaturedImageUrl { get; set; }
        public int ReadingTimeMinutes { get; set; } = 4; // Tahmini okuma süresi (Rehberlik & Blog için)
        public DateTime? EventDate { get; set; } // Etkinlik & Seminer tarihi (Haber & Etkinlik için)
        
        public int? AuthorId { get; set; }
        public virtual User? Author { get; set; }

        public DateTime PublishedAt { get; set; } = DateTime.UtcNow;
        public int ViewCount { get; set; } = 0;
        public bool IsPublished { get; set; } = true;
        public bool IsFeatured { get; set; } = false;

        // SEO Fields
        public string? MetaTitle { get; set; }
        public string? MetaDescription { get; set; }
        public string? MetaKeywords { get; set; }

        // Navigation
        public virtual ICollection<ArticleImage> Images { get; set; } = new List<ArticleImage>();
    }

    public class ArticleImage : BaseEntity
    {
        public int ArticleId { get; set; }
        public virtual Article Article { get; set; } = null!;

        public string ImageUrl { get; set; } = string.Empty;
        public string? Caption { get; set; }
        public int DisplayOrder { get; set; } = 0;
    }
}
