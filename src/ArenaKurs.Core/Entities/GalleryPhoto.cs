using ArenaKurs.Core.Common;

namespace ArenaKurs.Core.Entities
{
    public class GalleryPhoto : BaseEntity
    {
        public string Title { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;
        public string Category { get; set; } = "Sınıflar & Derslikler"; // Sınıflar & Derslikler, Kütüphane & Etüt, Soru Çözüm Ofisleri, Seminer & Rehberlik, Şube & Sosyal Alanlar
        public string? Branch { get; set; } = "Her İki Şube"; // "Arena Eşit Ağırlık Şubesi", "Arena Fen Şubesi", "Her İki Şube"
        public string? Description { get; set; }
        public int DisplayOrder { get; set; } = 0;
        public bool IsFeatured { get; set; } = false;
    }
}
