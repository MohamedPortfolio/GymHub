using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace GymHub.ViewModel.GymAdmin
{
    public class SectionVM
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string Description { get; set; } = string.Empty;

        public string? MainImage { get; set; } = "Default.png";

        public IFormFile? ImageFile { get; set; }
    }
}

