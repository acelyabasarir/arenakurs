using System;

namespace ArenaKurs.Core.Common
{
    public interface ISoftDeletable
    {
        bool IsDeleted { get; set; }
    }

    public abstract class BaseEntity : ISoftDeletable
    {
        public int Id { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
        public bool IsActive { get; set; } = true;
        public bool IsDeleted { get; set; } = false;
    }
}
