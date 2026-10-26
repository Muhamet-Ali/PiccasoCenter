using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Enums
{
    public enum ServiceSessionStatus
    {
        Open = 1,       // İşlem açık
        Completed = 2,  // İşlem tamamlandı
        Cancelled = 3   // İşlem iptal
    }
}
