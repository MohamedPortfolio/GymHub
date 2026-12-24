namespace GymHub.ViewModel.Customer
{
    public class ProfileVM : IValidatableObject
    {
        [Required(ErrorMessage = "First name is required.")]
        [MaxLength(50)]
        public string FName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Last name is required.")]
        [MaxLength(50)]
        public string LName { get; set; } = string.Empty;

        // Read-only account details (filled from the database, never bound from the form).
        public string Email { get; set; } = string.Empty;
        public string? UserName { get; set; }
        public DateTime JoinDate { get; set; }
        public string? MainImage { get; set; }

        // Profile photo upload / removal (optional).
        public IFormFile? ImageFile { get; set; }
        public bool RemoveImage { get; set; }

        public bool HasCustomImage =>
            !string.IsNullOrWhiteSpace(MainImage) &&
            !string.Equals(MainImage, "Default.png", StringComparison.OrdinalIgnoreCase);

        [Required(ErrorMessage = "Phone number is required.")]
        [Phone(ErrorMessage = "Please enter a valid phone number.")]
        [MaxLength(11, ErrorMessage = "Phone number cannot exceed 11 characters.")]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Address is required.")]
        [MaxLength(200)]
        public string Address { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        public DateOnly BirthDate { get; set; }

        public Gender Gender { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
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
