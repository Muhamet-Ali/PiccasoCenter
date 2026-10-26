using Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities
{
    public class Employee : BaseEntity
    {
        public Guid AppUserId { get; set; } // Kullanıcı kimliği
        public string Name { get; set; } = string.Empty; // Çalışan adı
        public bool IsActive { get; set; } = true; // Aktif çalışan

        public ICollection<ServiceSession> ServiceSessions { get; set; }
            = new List<ServiceSession>(); // Çalışanın işlemleri

        public ICollection<Appointment> Appointments { get; set; }
            = new List<Appointment>(); // Çalışanın randevuları
    }
}
