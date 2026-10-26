using Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities
{
    public class ServiceCategory : BaseEntity
    {
        public string NameEn { get; set; } = string.Empty; // İngilizce ad
        public string NameAr { get; set; } = string.Empty; // Arapça ad
        public bool IsActive { get; set; } = true; // Aktiflik durumu

        public ICollection<Service> Services { get; set; }
            = new List<Service>(); // Kategori hizmetleri
    }
}
