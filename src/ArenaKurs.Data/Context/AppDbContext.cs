using System;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using ArenaKurs.Core.Common;
using ArenaKurs.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace ArenaKurs.Data.Context
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users => Set<User>();
        public DbSet<Role> Roles => Set<Role>();
        public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
        public DbSet<AdminLog> AdminLogs => Set<AdminLog>();
        public DbSet<CourseProgram> CoursePrograms => Set<CourseProgram>();
        public DbSet<SuccessStory> SuccessStories => Set<SuccessStory>();
        public DbSet<ScholarshipExam> ScholarshipExams => Set<ScholarshipExam>();
        public DbSet<ScholarshipApplication> ScholarshipApplications => Set<ScholarshipApplication>();
        public DbSet<Catalog> Catalogs => Set<Catalog>();
        public DbSet<Article> Articles => Set<Article>();
        public DbSet<ArticleImage> ArticleImages => Set<ArticleImage>();
        public DbSet<Slider> Sliders => Set<Slider>();
        public DbSet<SiteSetting> SiteSettings => Set<SiteSetting>();
        public DbSet<CallbackRequest> CallbackRequests => Set<CallbackRequest>();
        public DbSet<ExamSchedule> ExamSchedules => Set<ExamSchedule>();
        public DbSet<GalleryPhoto> GalleryPhotos => Set<GalleryPhoto>();
        public DbSet<JobApplication> JobApplications => Set<JobApplication>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Global Soft Delete Filter
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                if (typeof(ISoftDeletable).IsAssignableFrom(entityType.ClrType))
                {
                    var parameter = Expression.Parameter(entityType.ClrType, "p");
                    var property = Expression.Property(parameter, nameof(ISoftDeletable.IsDeleted));
                    var filter = Expression.Lambda(Expression.Not(property), parameter);
                    entityType.SetQueryFilter(filter);
                }
            }

            // User Configuration
            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.Username).IsUnique();
                entity.HasIndex(e => e.Email).IsUnique();
                entity.Property(e => e.Username).IsRequired().HasMaxLength(60);
                entity.Property(e => e.Email).IsRequired().HasMaxLength(120);
                entity.Property(e => e.PasswordHash).IsRequired();
                entity.Property(e => e.FullName).IsRequired().HasMaxLength(120);
                entity.Property(e => e.PhoneNumber).HasMaxLength(30);

                entity.HasOne(e => e.Role)
                      .WithMany(r => r.Users)
                      .HasForeignKey(e => e.RoleId)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            // Role & Permissions Configuration
            modelBuilder.Entity<Role>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.Name).IsUnique();
                entity.Property(e => e.Name).IsRequired().HasMaxLength(60);
                entity.Property(e => e.Description).HasMaxLength(250);

                entity.HasMany(e => e.Permissions)
                      .WithOne(p => p.Role)
                      .HasForeignKey(p => p.RoleId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<RolePermission>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.ModuleName).IsRequired().HasMaxLength(60);
                entity.HasIndex(e => new { e.RoleId, e.ModuleName }).IsUnique();
            });

            // AdminLog Configuration
            modelBuilder.Entity<AdminLog>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Action).IsRequired().HasMaxLength(80);
                entity.Property(e => e.ModuleName).IsRequired().HasMaxLength(80);
                entity.Property(e => e.IpAddress).HasMaxLength(60);

                entity.HasOne(e => e.User)
                      .WithMany(u => u.AdminLogs)
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            // CourseProgram Configuration
            modelBuilder.Entity<CourseProgram>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.Slug).IsUnique();
                entity.Property(e => e.Title).IsRequired().HasMaxLength(160);
                entity.Property(e => e.Slug).IsRequired().HasMaxLength(180);
                entity.Property(e => e.TargetAudience).IsRequired().HasMaxLength(120);
                entity.Property(e => e.ShortDescription).IsRequired().HasMaxLength(350);
                entity.Property(e => e.WeeklyHours).HasMaxLength(80);
                entity.Property(e => e.Badge).HasMaxLength(60);
                entity.Property(e => e.MetaTitle).HasMaxLength(160);
                entity.Property(e => e.MetaDescription).HasMaxLength(300);
            });

            // SuccessStory Configuration
            modelBuilder.Entity<SuccessStory>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.StudentFullName).IsRequired().HasMaxLength(120);
                entity.Property(e => e.Ranking).IsRequired().HasMaxLength(100);
                entity.Property(e => e.SchoolOrUniversity).IsRequired().HasMaxLength(160);
                entity.Property(e => e.DepartmentOrHighSchool).HasMaxLength(160);
                entity.Property(e => e.Score).HasPrecision(6, 2);
            });

            // ScholarshipExam & Applications Configuration
            modelBuilder.Entity<ScholarshipExam>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.Slug).IsUnique();
                entity.Property(e => e.Title).IsRequired().HasMaxLength(180);
                entity.Property(e => e.Slug).IsRequired().HasMaxLength(200);
                entity.Property(e => e.TargetGrades).IsRequired().HasMaxLength(120);
                entity.Property(e => e.Sessions).IsRequired().HasMaxLength(120);
                entity.Property(e => e.Venue).IsRequired().HasMaxLength(200);

                entity.HasMany(e => e.Applications)
                      .WithOne(a => a.ScholarshipExam)
                      .HasForeignKey(a => a.ScholarshipExamId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ScholarshipApplication>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.ApplicationCode).IsUnique();
                entity.Property(e => e.ApplicationCode).IsRequired().HasMaxLength(40);
                entity.Property(e => e.StudentFullName).IsRequired().HasMaxLength(120);
                entity.Property(e => e.TcIdentityNumber).IsRequired().HasMaxLength(11);
                entity.Property(e => e.ParentFullName).IsRequired().HasMaxLength(120);
                entity.Property(e => e.ParentPhone).IsRequired().HasMaxLength(30);
                entity.Property(e => e.SelectedSession).IsRequired().HasMaxLength(30);
                entity.Property(e => e.ExamScore).HasPrecision(6, 2);
                entity.Property(e => e.DiscountRate).HasPrecision(5, 2);
            });

            // Catalog Configuration
            modelBuilder.Entity<Catalog>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Title).IsRequired().HasMaxLength(180);
                entity.Property(e => e.PdfFileUrl).IsRequired().HasMaxLength(350);
                entity.Property(e => e.CoverImageUrl).HasMaxLength(350);
            });

            // Article & ArticleImage Configuration
            modelBuilder.Entity<Article>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.Slug).IsUnique();
                entity.Property(e => e.Title).IsRequired().HasMaxLength(220);
                entity.Property(e => e.Slug).IsRequired().HasMaxLength(250);
                entity.Property(e => e.Category).IsRequired().HasMaxLength(80);
                entity.Property(e => e.Summary).IsRequired().HasMaxLength(400);
                entity.Property(e => e.MetaTitle).HasMaxLength(160);
                entity.Property(e => e.MetaDescription).HasMaxLength(300);

                entity.HasOne(e => e.Author)
                      .WithMany(u => u.Articles)
                      .HasForeignKey(e => e.AuthorId)
                      .OnDelete(DeleteBehavior.SetNull);

                entity.HasMany(e => e.Images)
                      .WithOne(i => i.Article)
                      .HasForeignKey(i => i.ArticleId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ArticleImage>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.ImageUrl).IsRequired().HasMaxLength(350);
                entity.Property(e => e.Caption).HasMaxLength(200);
            });

            // Slider Configuration
            modelBuilder.Entity<Slider>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Title).IsRequired().HasMaxLength(180);
                entity.Property(e => e.Subtitle).HasMaxLength(300);
                entity.Property(e => e.ImageUrl).IsRequired().HasMaxLength(350);
                entity.Property(e => e.ButtonText).HasMaxLength(60);
                entity.Property(e => e.ButtonUrl).HasMaxLength(250);
            });

            // SiteSetting Configuration
            modelBuilder.Entity<SiteSetting>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.Key).IsUnique();
                entity.Property(e => e.Key).IsRequired().HasMaxLength(80);
                entity.Property(e => e.Category).IsRequired().HasMaxLength(50);
            });

            // CallbackRequest Configuration
            modelBuilder.Entity<CallbackRequest>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.FullName).IsRequired().HasMaxLength(120);
                entity.Property(e => e.PhoneNumber).IsRequired().HasMaxLength(30);
                entity.Property(e => e.Email).HasMaxLength(120);
                entity.Property(e => e.GradeLevel).HasMaxLength(60);
                entity.Property(e => e.InterestedProgram).HasMaxLength(100);
                entity.Property(e => e.PreferredContactTime).HasMaxLength(60);
                entity.Property(e => e.Notes).HasMaxLength(500);
                entity.Property(e => e.AdminResultNotes).HasMaxLength(500);

                entity.HasOne(e => e.ContactedByUser)
                      .WithMany()
                      .HasForeignKey(e => e.ContactedByUserId)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            // ExamSchedule Configuration
            modelBuilder.Entity<ExamSchedule>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Title).IsRequired().HasMaxLength(180);
                entity.Property(e => e.Publisher).IsRequired().HasMaxLength(120);
                entity.Property(e => e.TargetGrades).IsRequired().HasMaxLength(120);
                entity.Property(e => e.Branch).HasMaxLength(100).HasDefaultValue("Her İki Şube");
                entity.Property(e => e.ExamTime).HasMaxLength(30).HasDefaultValue("10:00");
                entity.Property(e => e.Fee).HasPrecision(6, 2);
            });

            // GalleryPhoto Configuration
            modelBuilder.Entity<GalleryPhoto>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
                entity.Property(e => e.ImageUrl).IsRequired().HasMaxLength(500);
                entity.Property(e => e.Category).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Branch).HasMaxLength(100);
            });

            // JobApplication Configuration
            modelBuilder.Entity<JobApplication>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.FullName).IsRequired().HasMaxLength(120);
                entity.Property(e => e.Email).IsRequired().HasMaxLength(120);
                entity.Property(e => e.PhoneNumber).IsRequired().HasMaxLength(30);
                entity.Property(e => e.Position).IsRequired().HasMaxLength(120);
                entity.Property(e => e.PreferredBranch).IsRequired().HasMaxLength(100);
                entity.Property(e => e.ExperienceYears).HasMaxLength(50);
                entity.Property(e => e.EducationLevel).HasMaxLength(100);
                entity.Property(e => e.GraduationSchool).HasMaxLength(200);
                entity.Property(e => e.CvFilePath).HasMaxLength(500);
                entity.Property(e => e.Status).HasMaxLength(50).HasDefaultValue("Yeni");
            });
        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            var entries = ChangeTracker.Entries()
                .Where(e => e.Entity is BaseEntity && (e.State == EntityState.Added || e.State == EntityState.Modified));

            foreach (var entityEntry in entries)
            {
                var entity = (BaseEntity)entityEntry.Entity;
                if (entityEntry.State == EntityState.Added)
                {
                    entity.CreatedAt = DateTime.UtcNow;
                }
                else if (entityEntry.State == EntityState.Modified)
                {
                    entity.UpdatedAt = DateTime.UtcNow;
                }
            }

            return base.SaveChangesAsync(cancellationToken);
        }
    }
}
