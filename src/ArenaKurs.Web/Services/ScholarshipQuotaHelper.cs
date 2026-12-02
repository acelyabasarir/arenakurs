using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ArenaKurs.Core.Entities;
using ArenaKurs.Core.Enums;
using ArenaKurs.Data.Context;
using ArenaKurs.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace ArenaKurs.Web.Services
{
    public static class ScholarshipQuotaHelper
    {
        private static readonly ConcurrentDictionary<(int ExamId, int Grade), SemaphoreSlim> GradeLocks = new();

        public static SemaphoreSlim GetGradeLock(int examId, int grade)
        {
            return GradeLocks.GetOrAdd((examId, grade), _ => new SemaphoreSlim(1, 1));
        }

        public static string GetQuotaSettingKey(int examId) => $"ScholarshipQuotas_{examId}";

        public static async Task<List<ScholarshipGradeQuota>> GetQuotasForExamAsync(AppDbContext context, ScholarshipExam exam)
        {
            var settingKey = GetQuotaSettingKey(exam.Id);
            var setting = await context.SiteSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Key == settingKey && s.IsActive);

            List<ScholarshipGradeQuota> quotas;
            if (setting != null && !string.IsNullOrWhiteSpace(setting.Value))
            {
                quotas = ScholarshipGradeQuota.ParseQuotas(setting.Value);
            }
            else if (!string.IsNullOrWhiteSpace(exam.RulesAndConditions) && exam.RulesAndConditions.TrimStart().StartsWith("["))
            {
                // Backward compatibility: legacy JSON stored inside RulesAndConditions
                quotas = ScholarshipGradeQuota.ParseQuotas(exam.RulesAndConditions);
            }
            else
            {
                quotas = ScholarshipGradeQuota.GetDefaultQuotas();
            }

            var appCounts = await context.ScholarshipApplications
                .Where(a => a.ScholarshipExamId == exam.Id && a.IsActive && a.Status != ApplicationStatus.Cancelled)
                .GroupBy(a => a.CurrentGrade)
                .Select(g => new { Grade = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Grade, x => x.Count);

            foreach (var q in quotas)
            {
                q.RegisteredCount = appCounts.TryGetValue(q.Grade, out var count) ? count : 0;
            }

            return quotas.OrderBy(q => q.Grade).ToList();
        }

        public static async Task SaveQuotasForExamAsync(AppDbContext context, ScholarshipExam exam, List<ScholarshipGradeQuota> quotas)
        {
            var ordered = quotas.OrderBy(q => q.Grade).ToList();
            var json = ScholarshipGradeQuota.SerializeQuotas(ordered);
            var settingKey = GetQuotaSettingKey(exam.Id);

            var setting = await context.SiteSettings.FirstOrDefaultAsync(s => s.Key == settingKey);
            if (setting != null)
            {
                setting.Value = json;
                setting.UpdatedAt = DateTime.UtcNow;
                setting.IsActive = true;
            }
            else
            {
                await context.SiteSettings.AddAsync(new SiteSetting
                {
                    Key = settingKey,
                    Value = json,
                    Category = "Scholarship",
                    Description = $"{exam.Title} sınıf bazlı kontenjan yapılandırması",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                });
            }

            // If RulesAndConditions previously held raw JSON, restore clean human-readable default rules text
            if (!string.IsNullOrWhiteSpace(exam.RulesAndConditions) && exam.RulesAndConditions.TrimStart().StartsWith("["))
            {
                exam.RulesAndConditions = "1. Sınava katılım tamamen ücretsizdir.\n" +
                                          "2. Başvuru tamamlandığında üretilen Sınav Giriş Belgesi ile T.C. kimlik belgesinin sınav günü ibraz edilmesi zorunludur.\n" +
                                          "3. Adaylar seçtikleri seans saatinden en geç 30 dakika önce sınav salonunda hazır bulunmalıdır.";
            }

            exam.UpdatedAt = DateTime.UtcNow;
            await context.SaveChangesAsync();
        }

        public static bool IsHumanReadableRules(string? rulesAndConditions)
        {
            if (string.IsNullOrWhiteSpace(rulesAndConditions))
                return false;

            return !rulesAndConditions.TrimStart().StartsWith("[");
        }
    }
}
