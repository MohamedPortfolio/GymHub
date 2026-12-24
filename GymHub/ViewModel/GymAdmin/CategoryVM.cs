using System.ComponentModel.DataAnnotations;

namespace GymHub.ViewModel.GymAdmin
{
    public class CategoryVM
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Category title is required.")]
        [MaxLength(50, ErrorMessage = "Category title must not exceed 50 characters.")]
        public string Title { get; set; } = string.Empty;

        public bool Status { get; set; } = true;
    }
}
