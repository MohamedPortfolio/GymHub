namespace GymHub.Models
{
    public class GymSocialMedia
    {
        [Key]
        public int Id { get; set; }
        public string? Facebook { get; set; }
        public string? Twitter { get; set; }
        public string? Instagram { get; set; }
        public int GymId { get; set; }
        [ForeignKey(nameof(GymId))]
        public Gym Gym { get; set; }

    }
}
