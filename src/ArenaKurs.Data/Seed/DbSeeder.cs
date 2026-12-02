using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArenaKurs.Core.Entities;
using ArenaKurs.Core.Enums;
using ArenaKurs.Core.Security;
using ArenaKurs.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace ArenaKurs.Data.Seed
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(AppDbContext context, IPasswordHasher passwordHasher)
        {
            // 1. Roles & Permissions
            var modules = new[]
            {
                "CoursePrograms",
                "News",
                "Articles",
                "Scholarship",
                "SuccessStories",
                "Catalogs",
                "Sliders",
                "SiteSettings",
                "Users",
                "AdminLogs",
                "Callbacks",
                "ExamSchedules",
                "Gallery",
                "JobApplications",
                "Alumni"
            };

            if (!await context.Roles.AnyAsync())
            {
                var superAdminRole = new Role
                {
                    Name = "SuperAdmin",
                    Description = "Sistem üzerinde tam yetkiye sahip en üst düzey yönetici rolü."
                };

                foreach (var module in modules)
                {
                    superAdminRole.Permissions.Add(new RolePermission
                    {
                        ModuleName = module,
                        CanView = true,
                        CanCreate = true,
                        CanEdit = true,
                        CanDelete = true
                    });
                }

                var managerRole = new Role
                {
                    Name = "Yonetici",
                    Description = "Bursa Nilüfer şube ve öğrenci işlerini yöneten idari personel."
                };

                foreach (var module in modules)
                {
                    managerRole.Permissions.Add(new RolePermission
                    {
                        ModuleName = module,
                        CanView = true,
                        CanCreate = true,
                        CanEdit = true,
                        CanDelete = module != "Users" && module != "SiteSettings"
                    });
                }

                var editorRole = new Role
                {
                    Name = "Editor",
                    Description = "Haber, etkinlik, rehberlik blogu ve görsel içerikleri yöneten editör."
                };

                foreach (var module in new[] { "News", "Articles", "Sliders", "Catalogs", "SuccessStories", "Gallery" })
                {
                    editorRole.Permissions.Add(new RolePermission
                    {
                        ModuleName = module,
                        CanView = true,
                        CanCreate = true,
                        CanEdit = true,
                        CanDelete = false
                    });
                }

                var guidanceRole = new Role
                {
                    Name = "Rehberlik",
                    Description = "Rehberlik ve Psikolojik Danışmanlık (PDR) birimi yetkilisi."
                };

                guidanceRole.Permissions.Add(new RolePermission { ModuleName = "SuccessStories", CanView = true, CanCreate = true, CanEdit = true, CanDelete = false });
                guidanceRole.Permissions.Add(new RolePermission { ModuleName = "Articles", CanView = true, CanCreate = true, CanEdit = true, CanDelete = false });
                guidanceRole.Permissions.Add(new RolePermission { ModuleName = "News", CanView = true, CanCreate = true, CanEdit = false, CanDelete = false });
                guidanceRole.Permissions.Add(new RolePermission { ModuleName = "Scholarship", CanView = true, CanCreate = false, CanEdit = true, CanDelete = false });

                await context.Roles.AddRangeAsync(superAdminRole, managerRole, editorRole, guidanceRole);
                await context.SaveChangesAsync();
            }
            else
            {
                // Ensure existing administrative roles receive Alumni module permission without overwriting existing rules
                var adminRoles = await context.Roles
                    .Include(r => r.Permissions)
                    .Where(r => r.Name == "SuperAdmin" || r.Name == "Yonetici")
                    .ToListAsync();

                foreach (var role in adminRoles)
                {
                    if (!role.Permissions.Any(p => p.ModuleName == "Alumni"))
                    {
                        role.Permissions.Add(new RolePermission
                        {
                            ModuleName = "Alumni",
                            CanView = true,
                            CanCreate = true,
                            CanEdit = true,
                            CanDelete = role.Name == "SuperAdmin"
                        });
                    }
                }
                await context.SaveChangesAsync();
            }

            // 2. Default Super Admin User
            var superAdminRoleEntity = await context.Roles.FirstOrDefaultAsync(r => r.Name == "SuperAdmin");
            if (!await context.Users.AnyAsync(u => u.Username == "superadmin"))
            {
                var adminUser = new User
                {
                    Username = "superadmin",
                    Email = "admin@arenakurs.com",
                    FullName = "Arena Bursa Sistem Yöneticisi",
                    PhoneNumber = "05444512736",
                    IsSuperAdmin = true,
                    RoleId = superAdminRoleEntity?.Id,
                    PasswordHash = passwordHasher.HashPassword(
    Environment.GetEnvironmentVariable("ARENA_ADMIN_PASSWORD")
    ?? throw new InvalidOperationException(
        "ARENA_ADMIN_PASSWORD is not configured."
    )
),
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                };

                await context.Users.AddAsync(adminUser);
                await context.SaveChangesAsync();
            }

            var adminUserRef = await context.Users.FirstOrDefaultAsync(u => u.Username == "superadmin");

            // 3. Site Settings (Bursa / Nilüfer Two Official Branches)
            var bursaSettings = new Dictionary<string, (string Value, string Category, string Description)>
            {
                ["SiteName"] = ("Arena Kurs Bursa", "General", "Web sitesi ana başlığı"),
                ["SiteSlogan"] = ("Bursa Nilüfer'de YKS & LGS Derecelerinin Öncüsü", "General", "Kurumsal slogan"),
                ["PrimaryColor"] = ("#005C94", "Branding", "Arena Kurumsal Lacivert Tonu"),
                ["AccentColor"] = ("#F38322", "Branding", "Arena Dinamik Turuncu Tonu"),
                ["Phone"] = ("(0224) 502 21 97", "Contact", "Arena Eşit Ağırlık Şubesi Telefonu"),
                ["PhoneFen"] = ("(0224) 502 92 22", "Contact", "Arena Fen Şubesi Telefonu"),
                ["WhatsApp"] = ("05025022197", "Contact", "WhatsApp İletişim Hattı"),
                ["Email"] = ("bursa@arenakurs.com", "Contact", "Kurumsal E-Posta"),
                ["WorkingHours"] = ("09:00 - 19:30", "Contact", "Genel Çalışma Saatleri"),
                
                // Arena Eşit Ağırlık Şubesi
                ["BranchEaName"] = ("Arena Eşit Ağırlık Şubesi", "Branches", "Eşit Ağırlık Şube Adı"),
                ["BranchEaAddress"] = ("Üçevler Mah. Ritim Sk. No:12 Ofismer 2 İş Merkezi, Nilüfer / Bursa", "Branches", "Eşit Ağırlık Şube Adresi"),
                ["BranchEaPhone"] = ("(0224) 502 21 97", "Branches", "Eşit Ağırlık Şube Telefonu"),
                ["BranchEaHours"] = ("09:00 - 19:30", "Branches", "Eşit Ağırlık Şube Çalışma Saatleri"),

                // Arena Fen Şubesi (Sayısal)
                ["BranchFenName"] = ("Arena Fen Şubesi (Sayısal)", "Branches", "Fen Şube Adı"),
                ["BranchFenAddress"] = ("Bayraktepe Sk. No:17, Nilüfer / Bursa", "Branches", "Fen Şube Adresi"),
                ["BranchFenPhone"] = ("(0224) 502 92 22", "Branches", "Fen Şube Telefonu"),
                ["BranchFenHours"] = ("09:00 - 19:30", "Branches", "Fen Şube Çalışma Saatleri"),

                // Arena LGS / Ortaokul Şubesi
                ["BranchLgsName"] = ("Arena LGS / Ortaokul Şubesi", "Branches", "LGS / Ortaokul Şube Adı"),
                ["BranchLgsAddress"] = ("Konak Mah. Kuşburnu Sokak No:2, Nilüfer / Bursa", "Branches", "LGS / Ortaokul Şube Adresi"),
                ["BranchLgsPhone"] = ("(0224) 451 27 36", "Branches", "LGS / Ortaokul Şube Telefonu"),
                ["BranchLgsHours"] = ("09:00 - 19:30", "Branches", "LGS / Ortaokul Şube Çalışma Saatleri"),

                // 2027 Sınav Geri Sayım Sayacı (Admin Panelinden Güncellenebilir)
                ["Countdown_YksTytDate"] = ("2027-06-19T10:15:00", "Countdown", "2027 YKS - TYT Sınav Tarih ve Saati (Türkiye Saati YYYY-MM-DDTHH:mm:ss)"),
                ["Countdown_YksTytStatus"] = ("ÖSYM 2027 Sınav Takvimi (Resmi)", "Countdown", "2027 YKS - TYT Tarih Durum Notu"),
                ["Countdown_YksAytDate"] = ("2027-06-20T10:15:00", "Countdown", "2027 YKS - AYT Sınav Tarih ve Saati (Türkiye Saati YYYY-MM-DDTHH:mm:ss)"),
                ["Countdown_YksAytStatus"] = ("ÖSYM 2027 Sınav Takvimi (Resmi)", "Countdown", "2027 YKS - AYT Tarih Durum Notu"),
                ["Countdown_LgsDate"] = ("2027-06-13T09:30:00", "Countdown", "2027 LGS Sınav Tarih ve Saati (Türkiye Saati YYYY-MM-DDTHH:mm:ss)"),
                ["Countdown_LgsStatus"] = ("MEB 2027 Sınav Takvimi (Resmi)", "Countdown", "2027 LGS Tarih Durum Notu"),
                ["Countdown_IsEstimated"] = ("false", "Countdown", "Tarihler tahmini ise 'true', resmi ise 'false' yapınız"),

                ["InstagramUrl"] = ("https://instagram.com/arenakursbursa", "Social", "Instagram Hesabı"),
                ["YoutubeUrl"] = ("https://youtube.com/arenakursbursa", "Social", "YouTube Kanalı"),
                ["MetaDefaultTitle"] = ("Arena Kurs Bursa Nilüfer | YKS & LGS Hazırlık Merkezi", "SEO", "Varsayılan SEO Başlığı"),
                ["MetaDefaultDescription"] = ("Bursa Nilüfer Eşit Ağırlık ve Fen Şubelerimizle YKS ve LGS hazırlığında hedefinize ulaşın. Birebir soru çözümü ve kurumsal denemeler.", "SEO", "Varsayılan Meta Açıklaması")
            };

            foreach (var kvp in bursaSettings)
            {
                var existing = await context.SiteSettings.FirstOrDefaultAsync(s => s.Key == kvp.Key);
                if (existing == null)
                {
                    await context.SiteSettings.AddAsync(new SiteSetting
                    {
                        Key = kvp.Key,
                        Value = kvp.Value.Value,
                        Category = kvp.Value.Category,
                        Description = kvp.Value.Description
                    });
                }
            }

            // Clean legacy emoji from AnnouncementBar if present without altering other admin edits
            var legacyAnnouncement = await context.SiteSettings.FirstOrDefaultAsync(s => s.Key == "AnnouncementBar");
            if (legacyAnnouncement != null && legacyAnnouncement.Value.Contains("🔥"))
            {
                legacyAnnouncement.Value = legacyAnnouncement.Value.Replace("🔥", "").Trim();
                legacyAnnouncement.UpdatedAt = DateTime.UtcNow;
            }

            // 4. Sliders (Only seed if empty so admin changes and uploaded images are never overwritten)
            if (!await context.Sliders.AnyAsync())
            {
                var sliders = new List<Slider>
                {
                    new Slider
                    {
                        Title = "Bursa'da YKS ve LGS Hazırlığının Güçlü Adresi",
                        Subtitle = "Nilüfer şubelerimizde uzman kadro, haftalık birebir etüt ve ölçme-değerlendirme desteği.",
                        BadgeText = "Arena Eğitim Kurumları",
                        ButtonText = "Programları İncele",
                        ButtonUrl = "/Programlar",
                        SecondaryButtonText = "Bursluluk Sınavı",
                        SecondaryButtonUrl = "/Bursluluk",
                        ImageUrl = "https://images.unsplash.com/photo-1523240795612-9a054b0db644?q=80&w=1920&h=1080&auto=format&fit=crop",
                        DisplayOrder = 1,
                        IsActive = true
                    },
                    new Slider
                    {
                        Title = "Eşit Ağırlık ve Fen Şubelerimizle Hedeflerinize Odaklanın",
                        Subtitle = "Üçevler ve Bayraktepe yerleşkelerimizde modern derslikler, sessiz kütüphane ve birebir soru çözüm ofisleri.",
                        BadgeText = "Arena Eğitim Kurumları",
                        ButtonText = "Bursluluk Sınavı",
                        ButtonUrl = "/Bursluluk",
                        SecondaryButtonText = "İletişim & Şubeler",
                        SecondaryButtonUrl = "/Iletisim",
                        ImageUrl = "https://images.unsplash.com/photo-1524178232363-1fb2b075b655?q=80&w=1920&h=1080&auto=format&fit=crop",
                        DisplayOrder = 2,
                        IsActive = true
                    }
                };
                await context.Sliders.AddRangeAsync(sliders);
            }

            // 5. Course Programs (Only seed if empty)
            if (!await context.CoursePrograms.AnyAsync())
            {
                var programs = new List<CourseProgram>
            {
                new CourseProgram
                {
                    Title = "YKS (TYT - AYT) Şampiyonluk Hazırlık Programı",
                    Slug = "yks-hazirlik-kursu",
                    Category = CourseCategory.Yks,
                    TargetAudience = "12. Sınıf ve Mezun Adaylar",
                    WeeklyHours = "Haftalık 26 Saat Ders + 12 Saat Birebir Etüt",
                    Badge = "Bursa'nın En Çok Tercih Edileni",
                    ShortDescription = "Bursa Nilüfer Konak kampüsümüzde derece odaklı müfredat, 75 adet Türkiye geneli deneme, soru çözüm ofisleri ve haftalık birebir koçluk.",
                    FullContent = @"<h3>Bursa'da YKS Derecesine Giden En Sağlam Yol</h3>
<p>Arena Kurs Bursa YKS hazırlık modeli; Boğaziçi, ODTÜ, İTÜ, Koç ve Bursa Uludağ Tıp gibi seçkin fakülteleri hedefleyen öğrenciler için dizayn edilmiştir.</p>
<h4>Nilüfer Kampüsü Ayrıcalıkları:</h4>
<ul>
<li><strong>14-16 Kişilik Butik Seviye Grupları:</strong> Homojen sınıflarda yüksek konsantrasyon.</li>
<li><strong>75+ Kurumsal Türkiye Geneli Deneme:</strong> Özdebir, 3D, Bilgi Sarmal, Limit ve Arena Kurumsal Denemeleri.</li>
<li><strong>Sınırsız Soru Çözüm Ofisi:</strong> Takıldığın her soruyu öğretmenlerinle birebir çözme imkanı.</li>
<li><strong>Sessiz Kütüphane & Gece Etütleri:</strong> Sınav dönemlerinde saat 22:30'a kadar sessiz ve disiplinli çalışma ortamı.</li>
</ul>",
                    Features = "Haftalık Birebir Koçluk\n75+ Türkiye Geneli Deneme Sınavı\nSınırsız Soru Çözüm Ofisi\nSessiz Kütüphane & Gece Etütleri (22:30'a Kadar)\n14-16 Kişilik Butik Seviye Grupları",
                    IconCssClass = "academic-cap",
                    FeaturedImage = "https://images.unsplash.com/photo-1434030216411-0b793f4b4173?q=80&w=1080&h=720&auto=format&fit=crop",
                    DisplayOrder = 1,
                    IsFeatured = true,
                    MetaTitle = "YKS Kursu Bursa Nilüfer | TYT AYT Hazırlık - Arena Kurs",
                    MetaDescription = "Bursa Nilüfer'de YKS hazırlığında Türkiye dereceleri çıkaran Arena Kurs ile Boğaziçi ve Tıp hedefinize ulaşın."
                },
                new CourseProgram
                {
                    Title = "LGS 8. Sınıf Fen & Nitelikli Anadolu Liselerine Hazırlık",
                    Slug = "lgs-hazirlik-kursu",
                    Category = CourseCategory.Lgs,
                    TargetAudience = "8. Sınıf LGS Adayları",
                    WeeklyHours = "Haftalık 22 Saat Ders + 8 Saat Etüt",
                    Badge = "Tofaş & Bursa Fen Hedefi",
                    ShortDescription = "Tofaş Fen Lisesi, Bursa Fen Lisesi ve Nilüfer Borsa İstanbul Fen Lisesi'ne kazandıran yeni nesil beceri temelli soru atölyeleri.",
                    FullContent = @"<h3>Hayalindeki Fen Lisesine Arena Bursa ile Ulaş</h3>
<p>LGS mantık-muhakeme sorularında ezber değil, analitik düşünme gerekir. Arena LGS sistemi, öğrencilerin yeni nesil soru kalıplarını hızla çözmesini sağlar.</p>
<h4>LGS Şampiyonlar Grubu Detayları:</h4>
<ul>
<li>MEB Müfredatı ve Yeni Nesil Beceri Temelli Sorulara %100 Uyum</li>
<li>50+ Türkiye Geneli LGS Deneme Sınavı ile Gerçek Sıralama Takibi</li>
<li>PDR Destekli Sınav Kaygısı ve Motivasyon Koçluğu</li>
<li>Bireysel Eksik Kapatma ve Yeni Nesil Matematik Kampları</li>
</ul>",
                    Features = "Yeni Nesil Matematik Atölyesi\n50+ LGS Türkiye Geneli Deneme Sınavı\nBursa Fen & Tofaş Fen Mentorluğu\nAkıllı Ödev ve Veli Takip Portalı",
                    IconCssClass = "trophy",
                    FeaturedImage = "https://images.unsplash.com/photo-1580582932707-520aed937b7b?q=80&w=1080&h=720&auto=format&fit=crop",
                    DisplayOrder = 2,
                    IsFeatured = true,
                    MetaTitle = "LGS Kursu Bursa Nilüfer | 8. Sınıf LGS Hazırlık - Arena Kurs",
                    MetaDescription = "Bursa Nilüfer'de Tofaş Fen ve Bursa Fen Lisesi'ne en çok öğrenci yerleştiren şampiyon LGS hazırlık kursu."
                },
                new CourseProgram
                {
                    Title = "Ara Sınıf Akademik Güçlendirme (9, 10, 11. Sınıf)",
                    Slug = "ara-sinif-destek-programi",
                    Category = CourseCategory.AraSinif,
                    TargetAudience = "9, 10 ve 11. Sınıf Öğrencileri",
                    WeeklyHours = "Haftalık 14 Saat Ders + 6 Saat Etüt",
                    Badge = "Okul + TYT Temeli",
                    ShortDescription = "Bursa genelinde okul yazılılarında yüksek not ortalaması (OBP) ve 11. sınıftan itibaren sağlam TYT altyapısı kurma programı.",
                    FullContent = @"<h3>Sağlam Bir Temel, Güçlü Bir YKS Başarısı Demektir</h3>
<p>YKS başarısının %60'ı 9, 10 ve 11. sınıflarda kazanılan altyapı ve yüksek OBP puanı ile şekillenir. Arena Nilüfer Ara Sınıf Programı okul derslerini zirveye taşır.</p>",
                    Features = "Okul Yazılılarına Özel Hazırlık Kampları\nErken TYT Konu Tamamlama\nÖdev ve Soru Çözüm Disiplini\nBirebir Eksik Kapatma Masaları",
                    IconCssClass = "book-open",
                    FeaturedImage = "https://images.unsplash.com/photo-1497633762265-9d179a990aa6?q=80&w=1080&h=720&auto=format&fit=crop",
                    DisplayOrder = 3,
                    IsFeatured = true,
                    MetaTitle = "Ara Sınıf Kursu Bursa Nilüfer (9, 10, 11. Sınıf) - Arena Kurs",
                    MetaDescription = "Ara sınıflarda okul notlarınızı yükseltin, YKS temelinizi Bursa Nilüfer'de şimdiden sağlamlaştırın."
                },
                new CourseProgram
                {
                    Title = "Arena Bursa Türkiye Geneli Deneme Kulübü",
                    Slug = "deneme-kulubu",
                    Category = CourseCategory.DenemeKulubu,
                    TargetAudience = "Tüm Sınav Adayları (YKS & LGS)",
                    WeeklyHours = "Haftalık 2 Gerçek Sınav Provası",
                    Badge = "75+ Kurumsal Deneme",
                    ShortDescription = "Nilüfer kampüsümüzde resmi sınav saatinde Özdebir, 3D, Bilgi Sarmal ve Limit denemeleriyle haftalık Türkiye ve Bursa sıralaması.",
                    FullContent = @"<h3>Gerçek Sınav Deneyimini 75 Kez Yaşa!</h3>
<p>Sınav günü sürpriz yaşamamak için tüm yayınların Türkiye geneli denemelerini Nilüfer kampüsümüzde resmi sınav saatinde çözüyoruz.</p>",
                    Features = "Özdebir, 3D, Bilgi Sarmal, Limit, Apolar Denemeleri\nOptik Okuma ve Anında Türkiye & Bursa Sıralaması\nVideo Çözüm Desteği\nDetaylı Konu Kazanım Karnesi",
                    IconCssClass = "chart-bar",
                    FeaturedImage = "https://images.unsplash.com/photo-1456513080510-7bf3a84b82f8?q=80&w=1080&h=720&auto=format&fit=crop",
                    DisplayOrder = 4,
                    IsFeatured = true,
                    MetaTitle = "Türkiye Geneli Deneme Kulübü Bursa Nilüfer - Arena Kurs",
                    MetaDescription = "YKS ve LGS Türkiye Geneli Deneme Kulübü ile Bursa Nilüfer'de haftalık sınav provasını yaşayın."
                }
                };
                await context.CoursePrograms.AddRangeAsync(programs);
            }

            // 7. Scholarship Exam (Only seed if empty)
            if (!await context.ScholarshipExams.AnyAsync())
            {
                var exam = new ScholarshipExam
                {
                    Title = "2026-2027 Arena Bursa Nilüfer Kabul ve Bursluluk Sınavı",
                    Slug = "arena-bursa-nilufer-bursluluk-sinavi",
                    ExamDate = DateTime.UtcNow.AddDays(30),
                    ApplicationDeadline = DateTime.UtcNow.AddDays(26),
                    TargetGrades = "8, 9, 10, 11, 12. Sınıflar",
                    Sessions = "1. Seans: 10:00 | 2. Seans: 13:30 | 3. Seans: 16:00",
                    Venue = "Arena Nilüfer Merkez Kampüsü (Konak Mah. Kuşburnu Sokak No:2, Nilüfer/Bursa)",
                    Description = "Bursa Nilüfer şubelerimizde burs kazanmak ve seviye sınıflarımızda yerinizi ayırtmak için online başvuru yapın.",
                    RulesAndConditions = @"1. Sınava katılım tamamen ücretsizdir.
2. Başvuru tamamlandığında üretilen Sınav Giriş Belgesi ile T.C. kimlik belgesinin sınav günü ibraz edilmesi zorunludur.
3. Sınav Arena Eğitim Kurumları Nilüfer kampüslerinde gerçekleştirilecektir.
4. Adaylar seçtikleri seans saatinden en geç 30 dakika önce sınav salonunda hazır bulunmalıdır.",
                    IsRegistrationOpen = true
                };
                await context.ScholarshipExams.AddAsync(exam);
                await context.SaveChangesAsync();
            }

            // 8. Exam Schedules & Gallery Photos left intact in DB without overwriting (modules retired from UI)

            // 9. Articles (Only seed CounselingAndBlog if empty)
            if (!await context.Articles.AnyAsync(a => a.Type == ArticleType.CounselingAndBlog))
            {
                var blog1 = new Article
                {
                    Title = "YKS'de Derece Yaptıran 7 Altın Çalışma Kuralı",
                    Slug = "yks-derece-yaptiran-7-altin-kural",
                    Type = ArticleType.CounselingAndBlog,
                    Category = "YKS Rehberliği",
                    Summary = "Zaman yönetimi, haftalık net analizi, doğru deneme çözme sıklığı ve motivasyonu yüksek tutmanın bilimsel yolları.",
                    Content = @"<p>YKS bir maratondur ve bu maratonda en çok çalışan değil, en verimli ve stratejik çalışan zafere ulaşır. İşte Arena Bursa PDR Birimi'nden derece yaptıran temel kurallar:</p>
<h3>1. Konu Çalışması ile Soru Çözümü Arasındaki Denge</h3>
<p>Konuyu öğrenmek sadece ilk adımdır. Bilgiyi pekiştiren ve hız kazandıran unsur bol ve farklı tipte soru çözmektir.</p>
<h3>2. Deneme Sınavlarını Analiz Etmeden Geçmeyin</h3>
<p>Deneme çözmek eksikleri tespit etme aracıdır. Doğru analiz edilmeyen denemenin öğrenciye katkısı sınırlı kalır.</p>
<h3>3. Biyolojik Saatinizi Sınava Ayarlayın</h3>
<p>Her gün aynı saatte uyanmak ve sabah 10:15'te zihinsel olarak en aktif durumda olmak sınav başarısının görünmeyen kahramanıdır.</p>",
                    FeaturedImageUrl = "https://images.unsplash.com/photo-1434030216411-0b793f4b4173?q=80&w=1080&h=720&auto=format&fit=crop",
                    AuthorId = adminUserRef?.Id,
                    PublishedAt = DateTime.UtcNow.AddDays(-4),
                    ReadingTimeMinutes = 5,
                    ViewCount = 2140,
                    IsPublished = true,
                    IsFeatured = true,
                    MetaTitle = "YKS Çalışma Stratejisi | Arena Rehberlik",
                    MetaDescription = "YKS'de başarılı olmak isteyen öğrenciler için rehberlik uzmanlarımızdan kritik stratejiler."
                };

                var blog2 = new Article
                {
                    Title = "LGS Matematik Yeni Nesil Sorular Nasıl Çözülür? PDR Uzman Görüşü",
                    Slug = "lgs-matematik-yeni-nesil-sorular-nasil-cozulur",
                    Type = ArticleType.CounselingAndBlog,
                    Category = "LGS Taktikleri",
                    Summary = "Fen ve nitelikli Anadolu liselerini hedefleyen öğrenciler için beceri temelli matematik sorularında hız ve muhakeme kazanma yolları.",
                    Content = @"<p>Yeni nesil LGS matematik soruları sadece işlem değil; okuduğunu anlama, modelleme ve grafik yorumlama becerisi gerektirir.</p>
<h4>Yeni Nesil Sorularda Başarı Adımları:</h4>
<ul>
<li><strong>Soruyu Parçalara Ayırın:</strong> Uzun metinli sorularda verilen verileri küçük notlar halinde kenara yazın.</li>
<li><strong>Görsel ve Tabloları İnceleyin:</strong> Şekil ve grafikler sorunun çözümü için en kestirme ipucunu barındırır.</li>
<li><strong>Süre Yönetimini Denemelerde Oturtun:</strong> Takıldığınız soruyla inatlaşmayın, turlama tekniğini alışkanlık haline getirin.</li>
</ul>",
                    FeaturedImageUrl = "https://images.unsplash.com/photo-1456513080510-7bf3a84b82f8?q=80&w=1080&h=720&auto=format&fit=crop",
                    AuthorId = adminUserRef?.Id,
                    PublishedAt = DateTime.UtcNow.AddDays(-8),
                    ReadingTimeMinutes = 4,
                    ViewCount = 1760,
                    IsPublished = true,
                    IsFeatured = true,
                    MetaTitle = "LGS Matematik Yeni Nesil Soru Taktikleri | Arena Kurs",
                    MetaDescription = "LGS 8. sınıf öğrencileri için yeni nesil soru çözme stratejileri ve hız kazanma yöntemleri."
                };

                await context.Articles.AddRangeAsync(blog1, blog2);
            }

            await context.SaveChangesAsync();
        }
    }
}
