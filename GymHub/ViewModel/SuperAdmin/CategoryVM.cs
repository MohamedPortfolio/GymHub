namespace GymHub.ViewModel.SuperAdmin
{
    public class CategoryVM
    {
        public int Id { get; set; }
        [Required]
        [MaxLength(50)]
        public string Title { get; set; } = string.Empty;
        public bool Status { get; set; } = true;
    }
}
