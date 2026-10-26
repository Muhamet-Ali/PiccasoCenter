using Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities
{
    public class Service : BaseEntity
    {
        public Guid ServiceCategoryId { get; set; } // Kategori kimliği
        public string NameEn { get; set; } = string.Empty; // İngilizce ad
        public string NameAr { get; set; } = string.Empty; // Arapça ad
        public decimal Price { get; set; } // Vergisiz fiyat
        public bool IsActive { get; set; } = true; // Aktiflik durumu

        public ServiceCategory ServiceCategory { get; set; } = null!; // Bağlı kategori
    }
}
