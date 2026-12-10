namespace GymHub.Models
{
    public class CoachSubscription
    {
        [Key]
        public int Id { get; set; }
        public bool Status { get; set; } = true;
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }
        public DateTime StartDate { get; set; } = DateTime.UtcNow;
        public DateTime EndDate { get; set; }
        public int CustomerId { get; set; }
        [ForeignKey(nameof(CustomerId))]
        public Customer Customer { get; set; }
        public int? OrderId { get; set; }
        [ForeignKey(nameof(OrderId))]
        public Order? Order { get; set; }
        public int CoachId { get; set; }
        [ForeignKey(nameof(CoachId))]
        public Coach Coach { get; set; }
    }
}
