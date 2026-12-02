using System.ComponentModel.DataAnnotations;

namespace ArenaKurs.Web.Models
{
    public class ScoreCalculatorViewModel
    {
        public string ActiveTab { get; set; } = "yks"; // "yks" or "lgs"

        // OBP (Ortaöğretim Başarı Puanı)
        [Range(50, 100)]
        public double DiplomaGrade { get; set; } = 85;
        public bool IsBrokenObp { get; set; } = false; // Kırık OBP

        // TYT Netleri
        public double TytTurkceNet { get; set; } = 30;
        public double TytSosyalNet { get; set; } = 15;
        public double TytMatNet { get; set; } = 28;
        public double TytFenNet { get; set; } = 14;

        // AYT Netleri
        public double AytMatNet { get; set; } = 25;
        public double AytFizikNet { get; set; } = 10;
        public double AytKimyaNet { get; set; } = 10;
        public double AytBiyoNet { get; set; } = 9;

        public double AytEdebiyatNet { get; set; } = 0;
        public double AytTarih1Net { get; set; } = 0;
        public double AytCografya1Net { get; set; } = 0;

        // LGS Netleri
        public double LgsTurkceNet { get; set; } = 17;
        public double LgsMatNet { get; set; } = 15;
        public double LgsFenNet { get; set; } = 16;
        public double LgsInkilapNet { get; set; } = 10;
        public double LgsDinNet { get; set; } = 10;
        public double LgsIngilizceNet { get; set; } = 9;

        // Hesaplanan Sonuçlar
        public bool HasCalculated { get; set; } = false;
        public double CalculatedTytScore { get; set; }
        public double CalculatedAytSayScore { get; set; }
        public double CalculatedAytEaScore { get; set; }
        public double CalculatedLgsScore { get; set; }
        public string EstimatedRankingSay { get; set; } = string.Empty;
        public string EstimatedRankingEa { get; set; } = string.Empty;
        public string EstimatedRankingLgs { get; set; } = string.Empty;
    }
}
