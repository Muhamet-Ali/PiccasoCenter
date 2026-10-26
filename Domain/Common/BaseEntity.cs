using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Common
{
    public abstract class BaseEntity
    {
        public Guid Id { get; set; } = Guid.NewGuid(); // Kayıt kimliği
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow; // Oluşturulma zamanı
        public DateTime? UpdatedAt { get; set; } // Güncellenme zamanı
    }
}
