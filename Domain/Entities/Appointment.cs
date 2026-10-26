using Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities
{
    public class Appointment : BaseEntity
    {
        public Guid EmployeeId { get; set; } // Çalışan kimliği
        public DateTime StartsAt { get; set; } // Başlangıç zamanı
        public DateTime EndsAt { get; set; } // Bitiş zamanı

        public Employee Employee { get; set; } = null!; // Bağlı çalışan
    }
}
