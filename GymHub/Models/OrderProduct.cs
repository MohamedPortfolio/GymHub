namespace GymHub.Models
{
    public class OrderProduct
    {
        [Key]
        public int Id { get; set; }
        public string? Size { get; set; }
        [Range(1, 1000)]
        public int Quantity { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; }
        public string? Color { get; set; }
        public int OrderId { get; set; }
        [ForeignKey(nameof(OrderId))]
        public Order Order { get; set; }
        public int ProductId { get; set; }
        [ForeignKey(nameof(ProductId))]
        public Product Product { get; set; }
    }
}
