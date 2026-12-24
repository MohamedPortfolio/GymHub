using Microsoft.AspNetCore.Mvc.Rendering;

namespace GymHub.ViewModel.GymAdmin
{
    public class ProductVM
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? Description { get; set; }

        [Required]
        [Range(0, 999999)]
        public decimal Price { get; set; }

        [Required]
        [Range(0, 999999)]
        public int Stock { get; set; }

        public string? MainImage { get; set; } = "Default.png";

        public IFormFile? ImageFile { get; set; }

        public bool Status { get; set; } = true;

        [Required]
        public int CategoryId { get; set; }
        public string? CategoryName { get; set; }

        [Required]
        public int BrandId { get; set; }
        public string? BrandName { get; set; }

        public List<SelectListItem> Categories { get; set; } = new();
        public List<SelectListItem> Brands { get; set; } = new();
    }
}
