namespace GymHub.Models
{
    public class Brand
    {
        [Key]
        public int Id { get; set; }
        [MaxLength(50)]
        public string Name { get; set; }
        public bool Status { get; set; } = true;
        public string MainImage { get; set; } = "Default.png";
        public ICollection<Product> Products { get; set; } = new List<Product>();
    }
}

