using Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities
{
    public class Invoice : BaseEntity
    {
        public Guid ServiceSessionId { get; set; } // İşlem kimliği
        public string InvoiceNumber { get; set; } = string.Empty; // Fatura numarası
        public DateTime IssuedAt { get; set; } = DateTime.UtcNow; // Düzenlenme zamanı

        public ServiceSession ServiceSession { get; set; } = null!; // Bağlı işlem
    }
}
