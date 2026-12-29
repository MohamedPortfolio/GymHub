namespace GymHub.ViewModel.Identity
{
    public class RegisterVM : IValidatableObject
    {
        [Required]
        [MaxLength(50)]
        public string FName { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string LName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        [RegularExpression(@"^[^@]+$", ErrorMessage = "Username cannot be an email address. Use the Email field for email addresses.")]
        public string UserName { get; set; } = string.Empty;

        public Gender Gender { get; set; }

        [DataType(DataType.Date)]
        public DateOnly BirthDate { get; set; }

        [Required]
        [MaxLength(200)]
        public string Address { get; set; } = string.Empty;

        [Required]
        [Phone]
        [MaxLength(11)]
        public string Phone { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        [Compare(nameof(Password))]
        public string ConfirmPassword { get; set; } = string.Empty;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (!string.IsNullOrEmpty(UserName) && UserName.Any(char.IsWhiteSpace))
            {
                yield return new ValidationResult(
                    "Username cannot contain spaces. Use '_', '.', a number or another symbol instead.",
                    new[] { nameof(UserName) });
            }

            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            if (BirthDate == default)
            {
                yield return new ValidationResult("Birth date is required.", [nameof(BirthDate)]);
            }
            else if (BirthDate > today)
            {
                yield return new ValidationResult("Birth date cannot be in the future.", [nameof(BirthDate)]);
            }
            else if (BirthDate < new DateOnly(1900, 1, 1))
            {
                yield return new ValidationResult("Please enter a valid birth date.", [nameof(BirthDate)]);
            }

            if (!Enum.IsDefined(Gender))
            {
                yield return new ValidationResult("Please select a valid gender.", [nameof(Gender)]);
            }
        }
    }
}
