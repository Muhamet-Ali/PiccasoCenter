using Domain.Common;
using Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities
{
    public class Payment : BaseEntity
    {

        public Guid ServiceSessionId { get; set; } // Hesap kimliği
        public decimal Amount { get; set; } // Ödenen tutar
        public PaymentMethod Method { get; set; } // Nakit veya kart
        public DateTime PaidAt { get; set; } = DateTime.UtcNow; // Ödeme zamanı

        public ServiceSession ServiceSession { get; set; } = null!; // Bağlı hesap
    }
}
