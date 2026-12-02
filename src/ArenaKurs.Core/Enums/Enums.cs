namespace ArenaKurs.Core.Enums
{
    public enum CourseCategory
    {
        Yks = 1,          // YKS (TYT-AYT-YDT)
        Lgs = 2,          // LGS (8. Sınıf Hazırlık)
        AraSinif = 3,     // Ara Sınıflar (9, 10, 11 ve 5, 6, 7)
        DenemeKulubu = 4, // Türkiye Geneli Deneme Sınavı Kulübü
        OzelDers = 5,     // Birebir Özel Ders & Koçluk
        YazKampi = 6      // Yaz Kampı & Hızlandırma Programları
    }

    public enum ExamType
    {
        Yks = 1,
        Lgs = 2
    }

    public enum ArticleType
    {
        NewsAndEvents = 1,     // Kurumsal Haberler ve Etkinlikler
        CounselingAndBlog = 2  // Rehberlik, Motivasyon ve Başarı Blogu
    }

    public enum ApplicationStatus
    {
        Pending = 1,    // Başvuru Alındı / Onay Bekliyor
        Approved = 2,   // Başvuru Onaylandı / Sınav Giriş Belgesi Hazır
        Attended = 3,   // Sınava Katıldı
        Absent = 4,     // Sınava Katılmadı
        Cancelled = 5   // İptal Edildi
    }

    public enum CatalogCategory
    {
        Corporate = 1,     // Kurumsal Tanıtım ve Vizyon
        Publication = 2,   // Yayın, Soru Bankası ve Deneme Setleri
        ExamGuide = 3      // Sınav Rehberleri ve Tercih Kılavuzları
    }
}
