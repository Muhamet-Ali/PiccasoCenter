using Domain.Common;
using Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities
{
    public class ServiceSession : BaseEntity
    {
        public Guid EmployeeId { get; set; } // Çalışan kimliği
        public string? CustomerName { get; set; } // İsteğe bağlı isim
        public DateTime StartedAt { get; set; } = DateTime.UtcNow; // Başlangıç zamanı
        public DateTime? CompletedAt { get; set; } // Tamamlanma zamanı

        public ServiceSessionStatus Status { get; set; }
            = ServiceSessionStatus.Open; // Hesap durumu

        public decimal Subtotal { get; set; } // Vergisiz toplam
        public decimal TaxRate { get; set; } // Vergi yüzdesi
        public decimal TaxAmount { get; set; } // Vergi tutarı
        public decimal TotalAmount { get; set; } // Vergili toplam

        public Employee Employee { get; set; } = null!; // Bağlı çalışan
        public Invoice? Invoice { get; set; } // Hesabın faturası

        public ICollection<ServiceSessionItem> Items { get; set; }
            = new List<ServiceSessionItem>(); // Seçilen hizmetler

        public ICollection<Payment> Payments { get; set; }
            = new List<Payment>(); // Alınan ödemeler
    }
}
