using Application.DTOs.Services;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace PicassoSystem.Models
{
    public class ServiceFormViewModel
    {
        public ServiceEditDto Service { get; set; } = new ServiceEditDto();

        [BindNever]
        public IReadOnlyList<SelectListItem> Categories { get; set; } = Array.Empty<SelectListItem>();
    }
}
