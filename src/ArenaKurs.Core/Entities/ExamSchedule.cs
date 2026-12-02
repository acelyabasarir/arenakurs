using System;
using ArenaKurs.Core.Common;
using ArenaKurs.Core.Enums;

namespace ArenaKurs.Core.Entities
{
    public class ExamSchedule : BaseEntity
    {
        public string Title { get; set; } = string.Empty; // Örn: "Özdebir Türkiye Geneli YKS-1 (TYT & AYT)"
        public ExamType ExamType { get; set; } = ExamType.Yks;
        public string Publisher { get; set; } = string.Empty; // Örn: "Özdebir Yayınları", "3D", "Bilgi Sarmal"
        public DateTime ExamDate { get; set; }
        public string ExamTime { get; set; } = "10:00"; // Sınav Saati
        public string Branch { get; set; } = "Her İki Şube"; // "Arena Eşit Ağırlık Şubesi", "Arena Fen Şubesi", "Her İki Şube"
        public DateTime RegistrationDeadline { get; set; }
        public string TargetGrades { get; set; } = string.Empty; // Örn: "12. Sınıf & Mezun" veya "8. Sınıf"
        public decimal? Fee { get; set; } // Kayıtlı öğrencilere ücretsiz, dışarıdan katılım ücreti
        public string? Description { get; set; }
        public bool IsRegistrationOpen { get; set; } = true;
        public int DisplayOrder { get; set; } = 0;
    }
}
