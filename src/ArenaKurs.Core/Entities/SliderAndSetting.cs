using ArenaKurs.Core.Common;

namespace ArenaKurs.Core.Entities
{
    public class Slider : BaseEntity
    {
        public string Title { get; set; } = string.Empty;
        public string? Subtitle { get; set; }
        public string? BadgeText { get; set; } // e.g. "2025-2026 Erken Kayıt Dönemi Başladı"
        public string? ButtonText { get; set; } // e.g. "Programları İncele"
        public string? ButtonUrl { get; set; }
        public string? SecondaryButtonText { get; set; } // e.g. "Bursluluk Sınavına Başvur"
        public string? SecondaryButtonUrl { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public string? MobileImageUrl { get; set; }
        public int DisplayOrder { get; set; } = 0;
    }

    public class SiteSetting : BaseEntity
    {
        public string Key { get; set; } = string.Empty; // Unique key e.g. "SiteName", "Phone", "WhatsApp", "PrimaryColor"
        public string Value { get; set; } = string.Empty;
        public string Category { get; set; } = "General"; // General, Contact, Social, Branding, SEO
        public string? Description { get; set; }
    }
}
