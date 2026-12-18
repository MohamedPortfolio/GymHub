using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace GymHub.ViewModel
{
    public class SectionVM
    {
        [Key]
        public int Id { get; set; }

        [MaxLength(50)]
        public string Name { get; set; }

        [MaxLength(200)]
        public string Description { get; set; }

        public string? MainImage { get; set; } = "Default.png";

        public IFormFile? ImageFile { get; set; }

        public int GymId { get; set; }
    }
}