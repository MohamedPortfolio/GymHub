
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace GymHub.ViewModel
{
    public class CoachVM
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(30)]
        public string FName { get; set; }

        [Required]
        [MaxLength(30)]
        public string LName { get; set; }

        public string? Bio { get; set; }

        [Required]
        [Range(0, 999999)]
        public decimal Price { get; set; }

        public string? MainImage { get; set; } = "Default.png";

        public IFormFile? ImageFile { get; set; }

        public bool Status { get; set; } = true;

        [Required]
        public int SectionId { get; set; }
        public string? SectionName { get; set; }
    }
}
