using System.ComponentModel.DataAnnotations;

namespace ArenaKurs.Web.Models
{
    public class CallbackFormViewModel
    {
        [Required(ErrorMessage = "Lütfen adınızı ve soyadınızı giriniz.")]
        [StringLength(100)]
        [Display(Name = "Adınız Soyadınız")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Lütfen telefon numaranızı giriniz.")]
        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [Display(Name = "Telefon Numaranız")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Display(Name = "Sınıf / Hedef")]
        public string? GradeLevel { get; set; }

        [Display(Name = "İlgilendiğiniz Program")]
        public string? InterestedProgram { get; set; }

        [Display(Name = "Şube Tercihi")]
        public string? PreferredBranch { get; set; }

        [Display(Name = "Aranmak İstediğiniz Zaman")]
        public string? PreferredContactTime { get; set; }

        [Display(Name = "Eklemek İstediğiniz Not")]
        public string? Notes { get; set; }
    }
}
