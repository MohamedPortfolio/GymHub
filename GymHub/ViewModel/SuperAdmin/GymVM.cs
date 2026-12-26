namespace GymHub.ViewModel.SuperAdmin
{
    public class GymVM : GymContactFieldsVM
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Gym name is required.")]
        [MaxLength(50)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string? Description { get; set; }

        public string? MainImage { get; set; }

        public IFormFile? ImageFile { get; set; }

        public string? AdminUserId { get; set; }

        // Shared field used for both the gym phone and the admin account phone.
        [Required(ErrorMessage = "Phone number is required.")]
        [Phone]
        [MaxLength(20)]
        public string PhoneNumber { get; set; } = string.Empty;

        // Main location (optional on create/update; extra branches are in AdditionalAddresses).
        public Governorate Governorate { get; set; } = Governorate.Cairo;

        [MaxLength(100)]
        public string? City { get; set; }

        [MaxLength(200)]
        public string? Street { get; set; }

        // Only required when creating a new gym (the admin account password).
        [DataType(DataType.Password)]
        public string? AdminPassword { get; set; }

        // Read-only display values for the listing page.
        public string? AdminUserName { get; set; }
    }

    public class ResetGymAdminPasswordVM
    {
        public int GymId { get; set; }

        public string GymName { get; set; } = string.Empty;

        public string AdminEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "New password is required.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "New password must be at least 8 characters.")]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please confirm the new password.")]
        [DataType(DataType.Password)]
        [Compare(nameof(NewPassword), ErrorMessage = "The new password and confirmation do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
