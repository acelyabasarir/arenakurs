using ArenaKurs.Core.Common;
using ArenaKurs.Core.Enums;

namespace ArenaKurs.Core.Entities
{
    public class Catalog : BaseEntity
    {
        public string Title { get; set; } = string.Empty; // e.g. "2025 YKS Kurumsal Tanıtım Kataloğu"
        public string? Description { get; set; }
        public CatalogCategory Category { get; set; } = CatalogCategory.Corporate;
        public string PdfFileUrl { get; set; } = string.Empty;
        public string? CoverImageUrl { get; set; }
        public long? FileSizeBytes { get; set; }
        public int DownloadCount { get; set; } = 0;
        public int DisplayOrder { get; set; } = 0;
    }
}
