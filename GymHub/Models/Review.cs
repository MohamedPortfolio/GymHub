namespace GymHub.Models
{
    public class Review
    {
        [Key]
        public int Id { get; set; }
        [Range(1, 5)]
        public int Stars { get; set; }
        public bool? Status { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        [MaxLength(500)]
        public string? Comment { get; set; }
        public int GymId { get; set; }
        [ForeignKey(nameof(GymId))]
        public Gym Gym { get; set; }
        public int CustomerId { get; set; }
        [ForeignKey(nameof(CustomerId))]
        public Customer Customer { get; set; }

    }
}
