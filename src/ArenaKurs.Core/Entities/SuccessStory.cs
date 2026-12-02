using ArenaKurs.Core.Common;
using ArenaKurs.Core.Enums;

namespace ArenaKurs.Core.Entities
{
    public class SuccessStory : BaseEntity
    {
        public string StudentFullName { get; set; } = string.Empty;
        public ExamType ExamType { get; set; } = ExamType.Yks;
        public int ExamYear { get; set; } // e.g. 2024
        public string Ranking { get; set; } = string.Empty; // e.g. "Türkiye 42.si"
        public decimal? Score { get; set; } // e.g. 542.85
        public string SchoolOrUniversity { get; set; } = string.Empty; // e.g. "Boğaziçi Üniversitesi"
        public string? DepartmentOrHighSchool { get; set; } // e.g. "Bilgisayar Mühendisliği" veya LGS için "Galatasaray Lisesi"
        public string? Quote { get; set; } // Öğrenci/Veli Yorumu
        public string? PhotoUrl { get; set; }
        public int DisplayOrder { get; set; } = 0;
        public bool IsFeatured { get; set; } = true;
    }
}
