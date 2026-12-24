namespace GymHub.Models
{
    public class Coach
    {
        [Key]
        public int Id { get; set; }
        [MaxLength(30)]
        public string FName { get; set; }
        [MaxLength(30)]
        public string LName { get; set; }
        public string? Bio { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }
        public string? MainImage { get; set; } = "Default.png";
        public bool Status { get; set; } = true;
        public int SectionId { get; set; }
        [ForeignKey(nameof(SectionId))]
        public Section Section { get; set; }
        public ICollection<CoachSubscription> CoachSubscriptions { get; set; } = new List<CoachSubscription>();
        public ICollection<CartCoach> CartCoaches { get; set; } = new List<CartCoach>();
    }
}
