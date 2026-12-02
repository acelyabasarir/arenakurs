using System;
using System.Collections.Generic;
using ArenaKurs.Core.Common;

namespace ArenaKurs.Core.Entities
{
    public class Role : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }

        // Navigation
        public virtual ICollection<RolePermission> Permissions { get; set; } = new List<RolePermission>();
        public virtual ICollection<User> Users { get; set; } = new List<User>();
    }

    public class RolePermission : BaseEntity
    {
        public int RoleId { get; set; }
        public virtual Role Role { get; set; } = null!;

        public string ModuleName { get; set; } = string.Empty; // e.g., "Courses", "Articles", "Scholarship", "SuccessStories", "Catalogs", "Sliders", "Settings", "Users", "Logs"
        public bool CanView { get; set; } = true;
        public bool CanCreate { get; set; } = false;
        public bool CanEdit { get; set; } = false;
        public bool CanDelete { get; set; } = false;
    }

    public class User : BaseEntity
    {
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public string? AvatarUrl { get; set; }
        public bool IsSuperAdmin { get; set; } = false;

        public int? RoleId { get; set; }
        public virtual Role? Role { get; set; }

        public DateTime? LastLoginAt { get; set; }
        public string? LastLoginIp { get; set; }

        // Navigation
        public virtual ICollection<AdminLog> AdminLogs { get; set; } = new List<AdminLog>();
        public virtual ICollection<Article> Articles { get; set; } = new List<Article>();
    }

    public class AdminLog
    {
        public int Id { get; set; }
        public int? UserId { get; set; }
        public virtual User? User { get; set; }

        public string Action { get; set; } = string.Empty; // e.g., "Create", "Update", "Delete", "Login", "StatusChange"
        public string ModuleName { get; set; } = string.Empty; // e.g., "CourseProgram", "ScholarshipExam"
        public string? Details { get; set; }
        public string? IpAddress { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
