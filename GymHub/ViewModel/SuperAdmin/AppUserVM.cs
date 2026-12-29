namespace GymHub.ViewModel.SuperAdmin
{
    public class AppUserVM : IValidatableObject
    {
        public string? Id { get; set; }
        [Required]
        public string FullName { get; set; } = string.Empty;
        [Required]
        [RegularExpression(@"^[^@]+$", ErrorMessage = "Username cannot be an email address. Use the Email field for email addresses.")]
        public string UserName { get; set; } = string.Empty;
        [Phone]
        public string? PhoneNumber { get; set; }
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
        [DataType(DataType.Password)]
        public string? Password { get; set; }
        [DataType(DataType.Password)]
        [Compare(nameof(Password))]
        public string? ConfirmPassword { get; set; }
        public bool IsLocked { get; set; }
        public List<string> Roles { get; set; } = new();
        public List<string> AvailableRoles { get; set; } = new();
        public string? GymName { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (!string.IsNullOrEmpty(UserName) && UserName.Any(char.IsWhiteSpace))
            {
                yield return new ValidationResult(
                    "Username cannot contain spaces. Use '_', '.', a number or another symbol instead.",
                    new[] { nameof(UserName) });
            }
        }
    }
}
