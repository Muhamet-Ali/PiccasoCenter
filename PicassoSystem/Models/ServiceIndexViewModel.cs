using Application.DTOs.Services;

namespace PicassoSystem.Models
{
    public class ServiceIndexViewModel
    {
        public IReadOnlyList<ServiceListDto> Services { get; set; } = Array.Empty<ServiceListDto>();
        public IReadOnlyDictionary<Guid, int> MonthlySales { get; set; } = new Dictionary<Guid, int>();
    }
}
