using Domain.Enums;

namespace Application.DTOs.ServiceSessions
{
    public class BarberSessionHistoryDto
    {
        public Guid Id { get; set; }
        public string? CustomerName { get; set; }
        public DateTime StartedAt { get; set; }
        public ServiceSessionStatus Status { get; set; }
        public decimal TotalAmount { get; set; }
        public Guid? InvoiceId { get; set; }
        public string? InvoiceNumber { get; set; }
    }
}
