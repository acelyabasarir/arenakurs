using System;
using System.Collections.Generic;
using ArenaKurs.Core.Common;
using ArenaKurs.Core.Enums;

namespace ArenaKurs.Core.Entities
{
    public class ScholarshipExam : BaseEntity
    {
        public string Title { get; set; } = string.Empty; // e.g. "2025 Arena Bursluluk ve Kabul Sınavı"
        public string Slug { get; set; } = string.Empty;
        public DateTime ExamDate { get; set; }
        public DateTime ApplicationDeadline { get; set; }
        public string TargetGrades { get; set; } = string.Empty; // e.g. "4, 5, 6, 7, 8, 9, 10, 11. Sınıflar"
        public string Sessions { get; set; } = string.Empty; // e.g. "10:00, 13:30, 16:00"
        public string Venue { get; set; } = string.Empty; // Kampüsler / Sınav Binaları
        public string Description { get; set; } = string.Empty;
        public string? RulesAndConditions { get; set; }
        public bool IsRegistrationOpen { get; set; } = true;

        // Navigation
        public virtual ICollection<ScholarshipApplication> Applications { get; set; } = new List<ScholarshipApplication>();
    }

    public class ScholarshipApplication : BaseEntity
    {
        public int ScholarshipExamId { get; set; }
        public virtual ScholarshipExam ScholarshipExam { get; set; } = null!;

        // Sınav Giriş Belgesi & QR Doğrulama
        public string ApplicationCode { get; set; } = string.Empty; // Benzersiz Kod örn: ARN-2025-9A82
        public string QrCodeData { get; set; } = string.Empty; // QR içerik verisi / doğrulama linki veya token'ı
        public string? ExamRoomNumber { get; set; } // Salon No
        public string? ExamDeskNumber { get; set; } // Sıra No

        // Öğrenci Bilgileri
        public string StudentFullName { get; set; } = string.Empty;
        public string TcIdentityNumber { get; set; } = string.Empty;
        public DateTime? BirthDate { get; set; }
        public int CurrentGrade { get; set; } // 4, 5, 6, 7, 8, 9, 10, 11
        public string? CurrentSchool { get; set; }

        // Veli Bilgileri
        public string ParentFullName { get; set; } = string.Empty;
        public string ParentPhone { get; set; } = string.Empty;
        public string? ParentEmail { get; set; }

        // Tercihler & Seans
        public string? PreferredBranch { get; set; }
        public string SelectedSession { get; set; } = string.Empty; // Örn: 10:00

        // Değerlendirme & Sonuç
        public ApplicationStatus Status { get; set; } = ApplicationStatus.Pending;
        public decimal? ExamScore { get; set; }
        public decimal? DiscountRate { get; set; } // % Burs Oranı (örn: 50.00 => %50)
        public string? AdminNotes { get; set; }
    }
}
