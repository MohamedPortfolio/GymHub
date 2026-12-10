namespace GymHub.Models
{
    public class Cart
    {
        [Key]
        public int Id { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public int? PackageId { get; set; }
        [ForeignKey(nameof(PackageId))]
        public Package? Package { get; set; }
        public int? CoachId { get; set; }
        [ForeignKey(nameof(CoachId))]
        public Coach? Coach { get; set; }
        public int? GymId { get; set; }
        [ForeignKey(nameof(GymId))]
        public Gym? Gym { get; set; }
        public int CustomerId { get; set; }
        [ForeignKey(nameof(CustomerId))]
        public Customer Customer { get; set; }
        public ICollection<CartProduct> CartProducts { get; set; } = new List<CartProduct>();

    }
}
