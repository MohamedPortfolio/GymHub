namespace GymHub.Models
{
    /// <summary>
    /// A personal coach added to a per-gym cart as a line item (booked only when the order is placed).
    /// </summary>
    public class CartCoach
    {
        [Key]
        public int Id { get; set; }

        public int CartId { get; set; }
        [ForeignKey(nameof(CartId))]
        public Cart Cart { get; set; } = null!;

        public int CoachId { get; set; }
        [ForeignKey(nameof(CoachId))]
        public Coach Coach { get; set; } = null!;
    }
}
