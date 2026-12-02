using System.Collections.Generic;
using ArenaKurs.Core.Entities;

namespace ArenaKurs.Web.Models
{
    public class HomeViewModel
    {
        public List<Slider> Sliders { get; set; } = new();
        public List<CourseProgram> Programs { get; set; } = new();
        public List<SuccessStory> SuccessStories { get; set; } = new();
        public List<ExamSchedule> UpcomingExams { get; set; } = new();
        public List<Article> RecentArticles { get; set; } = new();
        public List<Article> RecentNews { get; set; } = new();
        public ScholarshipExam? ActiveScholarshipExam { get; set; }
        public Dictionary<string, string> Settings { get; set; } = new();
    }
}
