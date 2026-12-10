namespace GymHub.Models
{
    public class CartProduct
    {
        [Key]
        public int Id { get; set; }
        public string? Size { get; set; }
        [Range(1, 1000)]
        public int Quantity { get; set; }
        public string? Color { get; set; }
        public int CartId { get; set; }
        [ForeignKey(nameof(CartId))]
        public Cart Cart { get; set; }
        public int ProductId { get; set; }
        [ForeignKey(nameof(ProductId))]
        public Product Product { get; set; }
    }
}
