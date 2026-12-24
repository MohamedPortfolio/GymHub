namespace GymHub.Models
{
    public class Category
    {
        [Key]
        public int Id { get; set; }
        [MaxLength(50)]
        public string Title { get; set; }
        public bool Status { get; set; } = true;

        // Each gym owns its own store categories.
        public int GymId { get; set; }
        [ForeignKey(nameof(GymId))]
        public Gym Gym { get; set; }

        public ICollection<Product> Products { get; set; } = new List<Product>();
    }
}
