using System.ComponentModel.DataAnnotations;

namespace GymHub.ViewModel.GymAdmin
{
    public class BrandVM
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Brand name is required.")]
        [MaxLength(50, ErrorMessage = "Brand name must not exceed 50 characters.")]
        public string Name { get; set; } = string.Empty;

        public string? MainImage { get; set; }

        public bool Status { get; set; } = true;

        public IFormFile? ImageFile { get; set; }
    }
}
