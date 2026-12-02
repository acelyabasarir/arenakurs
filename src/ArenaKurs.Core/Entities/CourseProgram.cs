using ArenaKurs.Core.Common;
using ArenaKurs.Core.Enums;

namespace ArenaKurs.Core.Entities
{
    public class CourseProgram : BaseEntity
    {
        public string Title { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty; // URL SEO dostu: yks-hazirlik-kursu
        public CourseCategory Category { get; set; } = CourseCategory.Yks;
        public string TargetAudience { get; set; } = string.Empty; // e.g. "12. Sınıf ve Mezun Öğrenciler"
        public string? WeeklyHours { get; set; } // e.g. "Haftalık 24 Saat Ders + 12 Saat Etüt"
        public string? Badge { get; set; } // e.g. "En Çok Tercih Edilen", "Yeni Dönem"
        public string ShortDescription { get; set; } = string.Empty;
        public string FullContent { get; set; } = string.Empty; // Rich HTML
        
        // JSON or newline-delimited features for easy UI rendering
        public string? Features { get; set; } 
        
        public string? IconCssClass { get; set; } // e.g. "fa-graduation-cap" or SVG identifier
        public string? FeaturedImage { get; set; }
        public int DisplayOrder { get; set; } = 0;
        public bool IsFeatured { get; set; } = false;

        // SEO Fields
        public string? MetaTitle { get; set; }
        public string? MetaDescription { get; set; }
        public string? MetaKeywords { get; set; }
    }
}
