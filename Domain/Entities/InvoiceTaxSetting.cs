using Domain.Common;

namespace Domain.Entities
{
    public class InvoiceTaxSetting : BaseEntity
    {
        public decimal TaxRate { get; set; } = 5m;
    }
}
