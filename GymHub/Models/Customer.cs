namespace GymHub.Models
    {
        public enum Gender
        {
            Male,
            Female,
        }
        public class Customer
    {
        [Key]
        public int Id { get; set; }
        //ASP.NET Core Identity.عشان نربط سجل العميل ده بحساب دخوله في 
        public string? UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public ApplicationUser? User { get; set; }
        public DateOnly BirthDate { get; set; }
        public string? MainImage { get; set; } = "Default.png";
        public Gender Gender { get; set; }
        public DateTime JoinDate { get; set; } = DateTime.UtcNow;
        public string FName { get; set; }
        public string LName { get; set; }
        public string Address { get; set; }
        public string? Phone { get; set; } = "+20-000-000-0000";
        [DataType(DataType.EmailAddress)]
        public string Email { get; set; }

        //عشان ملف العميل يقدر يجيب كل اشتراكاته وطلباته وتقييماته.
        public ICollection<Cart> Carts { get; set; } = new List<Cart>();
        public ICollection<Order> Orders { get; set; } = new List<Order>();
        public ICollection<Review> Reviews { get; set; } = new List<Review>();
        public ICollection<Subscription> Subscriptions { get; set; } = new List<Subscription>();
        public ICollection<CoachSubscription> CoachSubscriptions { get; set; } = new List<CoachSubscription>();





    }
}
