namespace GymHub.Models
{
    public class Section
    {
        [Key]
        public int Id { get; set; }
        [MaxLength(50)]
        public string Name { get; set; }
        [MaxLength(200)]
        public string Description { get; set; }
        public string? MainImage { get; set; } = "Default.png";
        public int GymId { get; set; }
        [ForeignKey(nameof(GymId))]
        public Gym Gym { get; set; }

        //.Include(...).عشان صفحة السيكشن تسحبهم كلهم بـ 
        public ICollection<Coach> Coaches { get; set; } = new List<Coach>();
        public ICollection<Package> Packages { get; set; } = new List<Package>();

    }
}
