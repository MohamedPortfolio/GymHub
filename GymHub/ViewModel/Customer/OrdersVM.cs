namespace GymHub.ViewModel.Customer
{
    public class OrderListVM
    {
        public int Id { get; set; }
        public DateTime OrderDate { get; set; }
        public decimal TotalPrice { get; set; }
        public bool Status { get; set; }
        public PaymentMethod PaymentMethod { get; set; }
        public string GymName { get; set; } = string.Empty;
        public int ItemsCount { get; set; }
    }

    public class OrderDetailsVM
    {
        public int Id { get; set; }
        public DateTime OrderDate { get; set; }
        public decimal TotalPrice { get; set; }
        public bool Status { get; set; }
        public PaymentMethod PaymentMethod { get; set; }
        public string GymName { get; set; } = string.Empty;
        public string? GymEmail { get; set; }
        public List<OrderItemVM> Products { get; set; } = new();
        public SubscriptionSummaryVM? Subscription { get; set; }
        public List<CoachSubscriptionSummaryVM> CoachSubscriptions { get; set; } = new();
    }

    public class OrderItemVM
    {
        public int ProductId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? MainImage { get; set; }
        public string? Size { get; set; }
        public string? Color { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal => UnitPrice * Quantity;
    }

    public class SubscriptionSummaryVM
    {
        public int Id { get; set; }
        public string PackageTitle { get; set; } = string.Empty;
        public string SectionName { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public bool Status { get; set; }
    }

    public class CoachSubscriptionSummaryVM
    {
        public int Id { get; set; }
        public string CoachName { get; set; } = string.Empty;
        public string SectionName { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public bool Status { get; set; }
    }
}
