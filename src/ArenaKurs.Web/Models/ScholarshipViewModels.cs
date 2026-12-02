using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using ArenaKurs.Core.Entities;

namespace ArenaKurs.Web.Models
{
    public class ScholarshipGradeQuota
    {
        public int Grade { get; set; } // 8, 9, 10, 11, 12, etc.
        public string GradeName { get; set; } = string.Empty; // e.g. "8. Sınıf (LGS Hazırlık Grubu)"
        public int Quota { get; set; } = 100; // Kapasite
        public string ExamTime { get; set; } = "10:00";
        public string SessionName { get; set; } = "1. Seans (10:00)";
        public string TargetExam { get; set; } = "LGS";
        public bool IsOpen { get; set; } = true;

        // Calculated for views
        public int RegisteredCount { get; set; } = 0;
        public int RemainingQuota => Math.Max(0, Quota - RegisteredCount);
        public bool IsFull => RemainingQuota <= 0;

        public static List<ScholarshipGradeQuota> GetDefaultQuotas()
        {
            return new List<ScholarshipGradeQuota>
            {
                new ScholarshipGradeQuota { Grade = 8, GradeName = "8. Sınıf (LGS Hazırlık Grubu)", Quota = 120, ExamTime = "10:00", SessionName = "1. Seans (10:00)", TargetExam = "LGS", IsOpen = true },
                new ScholarshipGradeQuota { Grade = 9, GradeName = "9. Sınıf (Ara Sınıf Akademik Destek)", Quota = 80, ExamTime = "10:00", SessionName = "1. Seans (10:00)", TargetExam = "MEB Müfredat", IsOpen = true },
                new ScholarshipGradeQuota { Grade = 10, GradeName = "10. Sınıf (Ara Sınıf Akademik Destek)", Quota = 80, ExamTime = "13:30", SessionName = "2. Seans (13:30)", TargetExam = "MEB Müfredat", IsOpen = true },
                new ScholarshipGradeQuota { Grade = 11, GradeName = "11. Sınıf (YKS Ön Hazırlık)", Quota = 100, ExamTime = "13:30", SessionName = "2. Seans (13:30)", TargetExam = "YKS Temel", IsOpen = true },
                new ScholarshipGradeQuota { Grade = 12, GradeName = "12. Sınıf & Mezun (YKS Şampiyonluk)", Quota = 150, ExamTime = "16:00", SessionName = "3. Seans (16:00)", TargetExam = "TYT & AYT", IsOpen = true }
            };
        }

        public static List<ScholarshipGradeQuota> ParseQuotas(string? rawJson)
        {
            if (string.IsNullOrWhiteSpace(rawJson))
            {
                return GetDefaultQuotas();
            }

            try
            {
                var list = JsonSerializer.Deserialize<List<ScholarshipGradeQuota>>(rawJson);
                if (list != null && list.Count > 0)
                {
                    return list;
                }
            }
            catch
            {
                // Fallback if not JSON
            }

            return GetDefaultQuotas();
        }

        public static string SerializeQuotas(List<ScholarshipGradeQuota> quotas)
        {
            return JsonSerializer.Serialize(quotas, new JsonSerializerOptions { WriteIndented = false });
        }
    }

    public class ScholarshipPageViewModel
    {
        public ScholarshipExam? ActiveExam { get; set; }
        public List<ScholarshipGradeQuota> GradeQuotas { get; set; } = new();
        public ScholarshipApplyInputModel ApplyModel { get; set; } = new();
        public ScholarshipApplication? QueryResult { get; set; }
        public string? QueryErrorMessage { get; set; }
        public bool IsQuerySubmitted { get; set; }
    }

    public class ScholarshipApplyInputModel
    {
        public int ScholarshipExamId { get; set; }

        [Required(ErrorMessage = "Öğrenci adı soyadı zorunludur.")]
        [StringLength(100, ErrorMessage = "En fazla 100 karakter girebilirsiniz.")]
        [Display(Name = "Öğrenci Adı Soyadı")]
        public string StudentFullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "T.C. Kimlik Numarası zorunludur.")]
        [StringLength(11, MinimumLength = 11, ErrorMessage = "T.C. Kimlik Numarası 11 haneli olmalıdır.")]
        [RegularExpression("^[0-9]{11}$", ErrorMessage = "Geçerli bir T.C. Kimlik Numarası giriniz.")]
        [Display(Name = "T.C. Kimlik No")]
        public string TcIdentityNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Sınıf seviyesi seçimi zorunludur.")]
        [Range(4, 13, ErrorMessage = "Lütfen geçerli bir sınıf seçiniz.")]
        [Display(Name = "Mevcut Sınıf")]
        public int CurrentGrade { get; set; } = 8;

        [StringLength(120)]
        [Display(Name = "Şu Anki Okulu")]
        public string? CurrentSchool { get; set; }

        [Required(ErrorMessage = "Veli adı soyadı zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Veli Adı Soyadı")]
        public string ParentFullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Veli telefon numarası zorunludur.")]
        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [Display(Name = "Veli Telefon Numarası")]
        public string ParentPhone { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [Display(Name = "Veli E-Posta")]
        public string? ParentEmail { get; set; }

        [Required(ErrorMessage = "Lütfen bir sınav seansı seçiniz.")]
        [Display(Name = "Sınav Seansı")]
        public string SelectedSession { get; set; } = string.Empty;

        [Display(Name = "Tercih Edilen Kampüs/Şube")]
        public string? PreferredBranch { get; set; }

        [Range(typeof(bool), "true", "true", ErrorMessage = "Lütfen sınav kurallarını ve KVKK metnini onaylayınız.")]
        public bool KvkkConsent { get; set; }
    }
}
