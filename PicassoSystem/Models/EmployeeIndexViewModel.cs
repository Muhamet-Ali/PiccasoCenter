using Application.DTOs.Employees;

namespace PicassoSystem.Models
{
    public class EmployeeIndexViewModel
    {
        public IReadOnlyList<EmployeeListDto> Employees { get; set; } = Array.Empty<EmployeeListDto>();
        public IReadOnlyDictionary<Guid, EmployeeActivityDto> Activity { get; set; } = new Dictionary<Guid, EmployeeActivityDto>();
    }
}
