using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Employees
{
    public class EmployeeEditDto
    {
        [Required(ErrorMessage = "The {0} field is required."), StringLength(200, ErrorMessage = "The field {0} must be a string with a maximum length of {1}.")]
        [Display(Name = "Name")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "The {0} field is required."), StringLength(256, ErrorMessage = "The field {0} must be a string with a maximum length of {1}.")]
        [Display(Name = "Username")]
        public string UserName { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string? Password { get; set; }
    }
}
