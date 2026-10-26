using Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities
{
    public class ServiceSessionItem : BaseEntity
    {

        public Guid ServiceSessionId { get; set; } // Hesap kimliği
        public Guid ServiceId { get; set; } // Hizmet kimliği
        public int Quantity { get; set; } = 1; // Hizmet adedi
        public decimal Amount { get; set; } // Vergisiz satır tutarı

        public ServiceSession ServiceSession { get; set; } = null!; // Bağlı hesap
        public Service Service { get; set; } = null!; // Seçilen hizmet
    }
}
