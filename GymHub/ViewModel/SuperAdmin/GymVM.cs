using Microsoft.AspNetCore.Mvc.Rendering;

namespace GymHub.ViewModel.SuperAdmin
{
    public class GymVM
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string? Description { get; set; }

        public string? MainImage { get; set; }

        public IFormFile? ImageFile { get; set; }

        public string? AdminUserId { get; set; }

        public string? AdminFullName { get; set; }

        public string? AdminUserName { get; set; }

        [Phone]
        public string? AdminPhoneNumber { get; set; }

        [DataType(DataType.Password)]
        public string? AdminPassword { get; set; }
    }
}
