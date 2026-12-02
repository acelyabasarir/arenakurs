using System;
using ArenaKurs.Core.Common;

namespace ArenaKurs.Core.Entities
{
    public class CallbackRequest : BaseEntity
    {
        public string FullName { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? GradeLevel { get; set; } // Örn: 12. Sınıf, Mezun, 8. Sınıf (LGS), vb.
        public string? InterestedProgram { get; set; } // YKS, LGS, Bursluluk, vb.
        public string? PreferredContactTime { get; set; } // Sabah, Öğle, Akşam, Hemen
        public string? Notes { get; set; }
        
        public bool IsContacted { get; set; } = false;
        public DateTime? ContactedAt { get; set; }
        public int? ContactedByUserId { get; set; }
        public virtual User? ContactedByUser { get; set; }
        public string? AdminResultNotes { get; set; }
    }
}
