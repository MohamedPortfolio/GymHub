namespace GymHub.Models
{
    public enum Size
    {
        Small,
        Medium,
        Large,
        XLarge,
        XXLarge,
        XXXLarge,
        XXXXLarge,
        XXXXXLarge
    }
    public class ProductSize
    {
        [Key]
        public int Id { get; set; }
        public Size? Size { get; set; } 
        public int ProductId { get; set; }
        [ForeignKey(nameof(ProductId))]
        public Product Product { get; set; }
    }
}
