using System.ComponentModel.DataAnnotations;

using Microsoft.Extensions.Localization;

namespace PicassoSystem.Models
{
    public class LoginViewModel : IValidatableObject
    {
        public string? Identifier { get; set; }

        [DataType(DataType.Password)]
        public string? Password { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var text = validationContext.GetService(typeof(IStringLocalizer<SharedResource>)) as IStringLocalizer<SharedResource>;
            if (string.IsNullOrWhiteSpace(Identifier) || Identifier.Length > 256)
            {
                yield return new ValidationResult(
                    text?["Enter your username or email (up to 256 characters)."].Value ?? "Enter your username or email (up to 256 characters).",
                    new[] { nameof(Identifier) });
            }

            if (string.IsNullOrEmpty(Password) || Password.Length > 1024)
            {
                yield return new ValidationResult(
                    text?["Enter your password (up to 1024 characters)."].Value ?? "Enter your password (up to 1024 characters).",
                    new[] { nameof(Password) });
            }
        }
    }
}
