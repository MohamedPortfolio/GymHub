namespace GymHub.Models
{
    public class GymSubImage
    {
        [Key]
        public int Id { get; set; }
        public string? SubImage { get; set; } = "Default.png";
        public int GymId { get; set; }
        [ForeignKey(nameof(GymId))]
        public Gym Gym { get; set; }
    }
}
