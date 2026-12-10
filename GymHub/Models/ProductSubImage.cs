namespace GymHub.Models
{
    public class ProductSubImage
    {
        [Key]
        public int Id { get; set; }
        [MaxLength(50)]
        public string? SubImage { get; set; } = "Default.png";
        public int ProductId { get; set; }
        [ForeignKey(nameof(ProductId))]
        public Product Product { get; set; }
    }
}
