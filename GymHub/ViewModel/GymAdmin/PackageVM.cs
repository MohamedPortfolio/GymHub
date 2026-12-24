using Microsoft.AspNetCore.Mvc.Rendering;

namespace GymHub.ViewModel.GymAdmin
{
    public class PackageVM
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [Range(0, 999999)]
        public decimal Price { get; set; }

        public bool Status { get; set; } = true;

        [Range(0, 1000)]
        public int? Invitation { get; set; }

        [Range(0, 1000)]
        public int? Freeze { get; set; }

        [Range(0, 1000)]
        public int? Massage { get; set; }

        [Range(0, 1000)]
        public int? Spa { get; set; }

        [Required]
        [Range(1, 3650)]
        public int Duration { get; set; }

        [Required]
        public int SectionId { get; set; }

        public string? SectionName { get; set; }

        public List<SelectListItem> Sections { get; set; } = new();
    }
}