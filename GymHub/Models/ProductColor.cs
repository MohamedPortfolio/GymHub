namespace GymHub.Models
{
    public enum Color
    {
        Red,
        Blue,
        Green,
        Yellow,
        Black,
        White,
        Gray,
        Orange,
        Purple,
        Pink,
        Brown,
        Cyan,
    }
    public class ProductColor
    {
        [Key]
        public int Id { get; set; }
        public Color? Color { get; set; }
        public int ProductId { get; set; }
        [ForeignKey(nameof(ProductId))]
        public Product Product { get; set; }
    }
}
