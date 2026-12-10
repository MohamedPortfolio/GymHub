namespace GymHub.Models
{
    public class Package
    {
        public int Id { get; set; }
        [MaxLength(50)]
        public string Title { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }
        public bool Status { get; set; } = true;
        public int? Invitation { get; set; }
        public int? Freeze { get; set; }
        public int? Massage{ get; set; }
        public int? Spa { get; set; }
        public int Duration { get; set; }
        public int SectionId { get; set; }
        [ForeignKey(nameof(SectionId))]
        public Section Section { get; set; }

        //Navigation Properties:
        ICollection<Subscription> Subscriptions { get; set; } = new List<Subscription>();
        ICollection<Cart> Carts { get; set; } = new List<Cart>();

    }
}
