namespace GymHub.Models
{
    public enum PaymentMethod
    {
        Cash,
        CreditCard,
        PayPal
    }
    public class Order
    {
        public int Id { get; set; }
        public bool Status { get; set; }
        public PaymentMethod PaymentMethod { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalPrice { get; set; }
        public DateTime OrderDate { get; set; } = DateTime.Now;
        public int GymId { get; set; }
        [ForeignKey(nameof(GymId))]
        public Gym Gym { get; set; }
        public int CustomerId { get; set; }
        [ForeignKey(nameof(CustomerId))]
        public Customer Customer { get; set; }
        public ICollection<OrderProduct> OrderProducts { get; set; } = new List<OrderProduct>();

        //لو حبيت اعرضهم في تفاصيل الفاتورة:
        public Subscription? Subscription { get; set; }
        public ICollection<CoachSubscription> CoachSubscriptions { get; set; } = new List<CoachSubscription>();
    }
}
