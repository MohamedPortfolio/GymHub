namespace GymHub.Models
{
    public class Category
    {
        [Key]
        public int Id { get; set; }
        [MaxLength(50)]
        public string Title { get; set; }
        public bool Status { get; set; } = true;
        public ICollection<Product> Products { get; set; } = new List<Product>();
    }
}
