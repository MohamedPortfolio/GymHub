using Microsoft.AspNetCore.Mvc.Rendering;

namespace GymHub.ViewModel.GymAdmin
{
    public class CoachVM
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(30)]
        public string FName { get; set; } = string.Empty;

        [Required]
        [MaxLength(30)]
        public string LName { get; set; } = string.Empty;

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

        public List<SelectListItem> Sections { get; set; } = new();
    }
}