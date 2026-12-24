using System.ComponentModel.DataAnnotations;

namespace GymHub.ViewModel.GymAdmin
{
    public class GymProfileVM : GymContactFieldsVM
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Gym name is required.")]
        [MaxLength(50, ErrorMessage = "Gym name must not exceed 50 characters.")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone number is required.")]
        [Phone(ErrorMessage = "Please enter a valid phone number.")]
        [MaxLength(20)]
        public string PhoneNumber { get; set; } = string.Empty;

        [MaxLength(2000, ErrorMessage = "Description must not exceed 2000 characters.")]
        public string? Description { get; set; }

        public Governorate Governorate { get; set; } = Governorate.Cairo;

        [Required(ErrorMessage = "City is required.")]
        [MaxLength(100)]
        public string City { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? Street { get; set; }

        [MaxLength(300)]
        public string? Facebook { get; set; }

        [MaxLength(300)]
        public string? Twitter { get; set; }

        [MaxLength(300)]
        public string? Instagram { get; set; }

        public string? MainImage { get; set; }

        public IFormFile? ImageFile { get; set; }
    }
}
