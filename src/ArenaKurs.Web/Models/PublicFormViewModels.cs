using System.ComponentModel.DataAnnotations;

namespace ArenaKurs.Web.Models
{
    public class ContactFormViewModel
    {
        [Required(ErrorMessage = "Ad Soyad alanı zorunludur.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Ad Soyad en az 2, en fazla 100 karakter olmalıdır.")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Telefon numarası zorunludur.")]
        [StringLength(25, MinimumLength = 10, ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        public string PhoneNumber { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [StringLength(120)]
        public string? Email { get; set; }

        [StringLength(100)]
        public string? PreferredBranch { get; set; }

        [StringLength(80)]
        public string? Subject { get; set; }

        [Required(ErrorMessage = "Lütfen mesajınızı yazınız.")]
        [StringLength(450, MinimumLength = 10, ErrorMessage = "Mesajınız en az 10, en fazla 450 karakter olmalıdır.")]
        public string Message { get; set; } = string.Empty;

        [Range(typeof(bool), "true", "true", ErrorMessage = "Kişisel verilerin işlenmesine ilişkin aydınlatma metnini onaylamanız gerekmektedir.")]
        public bool KvkkConsent { get; set; }

        // Honeypot anti-spam field (must stay empty)
        public string? Website { get; set; }
    }

    public class AlumniApplicationInputModel
    {
        [Required(ErrorMessage = "Ad Soyad alanı zorunludur.")]
        [StringLength(120, MinimumLength = 2, ErrorMessage = "Ad Soyad en az 2, en fazla 120 karakter olmalıdır.")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mezuniyet yılı zorunludur.")]
        [Range(1995, 2030, ErrorMessage = "Geçerli bir mezuniyet yılı giriniz.")]
        public int GraduationYear { get; set; } = 2024;

        [Required(ErrorMessage = "Üniversite bilgisi zorunludur.")]
        [StringLength(180, MinimumLength = 2, ErrorMessage = "Üniversite adı geçersiz.")]
        public string University { get; set; } = string.Empty;

        [Required(ErrorMessage = "Bölüm bilgisi zorunludur.")]
        [StringLength(110, MinimumLength = 2, ErrorMessage = "Bölüm adı geçersiz.")]
        public string Department { get; set; } = string.Empty;

        [Required(ErrorMessage = "Telefon numarası zorunludur.")]
        [StringLength(30, MinimumLength = 10, ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta adresi zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [StringLength(120)]
        public string Email { get; set; } = string.Empty;

        [StringLength(1500, ErrorMessage = "Mesaj en fazla 1500 karakter olabilir.")]
        public string? Message { get; set; }

        [Range(typeof(bool), "true", "true", ErrorMessage = "Kişisel verilerin işlenmesine ilişkin KVKK aydınlatma metnini onaylamanız gerekmektedir.")]
        public bool KvkkConsent { get; set; }

        // Honeypot anti-spam field
        public string? Website { get; set; }
    }

    public class JobApplicationInputModel
    {
        [Required(ErrorMessage = "Ad Soyad alanı zorunludur.")]
        [StringLength(120, MinimumLength = 2)]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta adresi zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [StringLength(120)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Telefon numarası zorunludur.")]
        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [StringLength(30, MinimumLength = 10)]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Başvurulan pozisyon zorunludur.")]
        [StringLength(120)]
        public string Position { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tercih edilen şube zorunludur.")]
        [StringLength(100)]
        public string PreferredBranch { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string ExperienceYears { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string EducationLevel { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mezun olunan okul/bölüm zorunludur.")]
        [StringLength(200)]
        public string GraduationSchool { get; set; } = string.Empty;

        [StringLength(2000)]
        public string? CoverLetter { get; set; }

        [Range(typeof(bool), "true", "true", ErrorMessage = "KVKK aydınlatma metnini onaylamanız gerekmektedir.")]
        public bool KvkkConsent { get; set; }

        public string? Website { get; set; }
    }
}
