namespace GymHub.ViewModel.SuperAdmin
{
    public class BrandVM
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string Name { get; set; } = string.Empty;

        public string? MainImage { get; set; }

        public bool Status { get; set; } = true;

        public IFormFile? ImageFile { get; set; }
    }
}
