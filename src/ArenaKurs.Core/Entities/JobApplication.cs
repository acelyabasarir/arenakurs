using System;
using ArenaKurs.Core.Common;

namespace ArenaKurs.Core.Entities
{
    public class JobApplication : BaseEntity
    {
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Position { get; set; } = string.Empty; // Başvurulan Branş / Pozisyon
        public string PreferredBranch { get; set; } = string.Empty; // "Arena Eşit Ağırlık Şubesi", "Arena Fen Şubesi", "Her İki Şube de Uygun"
        public string ExperienceYears { get; set; } = string.Empty; // "Yeni Mezun", "1-3 Yıl", "3-5 Yıl", "5-10 Yıl", "10+ Yıl"
        public string EducationLevel { get; set; } = string.Empty; // "Lisans", "Yüksek Lisans", "Doktora"
        public string GraduationSchool { get; set; } = string.Empty; // Mezun Olduğu Üniversite & Bölüm
        public string? CvFilePath { get; set; } // PDF Dosya Yolu
        public string? CoverLetter { get; set; } // Ön Yazı / Kendinizi Tanıtın
        public bool KvkkConsent { get; set; } = true;
        public string Status { get; set; } = "Yeni"; // "Yeni", "İncelendi", "Mülakata Çağrıldı", "Olumlu", "Olumsuz", "Arşivlendi"
        public string? AdminNotes { get; set; }
    }
}
