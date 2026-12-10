namespace GymHub.Models
{
    public class GymPhone
    {
        [Key]
        public int Id { get; set; }
        public string? Phone { get; set; } = "+20-000-000-0000";
        public int GymId { get; set; }
        [ForeignKey(nameof(GymId))]
        public Gym Gym { get; set; }
    }
}
