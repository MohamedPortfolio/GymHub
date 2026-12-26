namespace GymHub.ViewModel.GymAdmin
{
    public class GymDashboardVM
    {
        public string GymName { get; set; } = string.Empty;
        public int TotalSections { get; set; }
        public int TotalPackages { get; set; }
        public int TotalCoaches { get; set; }
        public int TotalProducts { get; set; }
        public int TotalOrders { get; set; }
        public int ActiveSubscriptions { get; set; }

        public int PendingOrders { get; set; }
        public int CompletedOrders { get; set; }
        public decimal TotalRevenue { get; set; }

        public int ExpiredSubscriptions { get; set; }
        public int ActiveCoachSubscriptions { get; set; }
        public int TotalCoachSubscriptions { get; set; }

        public int ActiveMembers => ActiveSubscriptions + ActiveCoachSubscriptions;
        public int CancelledOrInactiveSubscriptions =>
            Math.Max(0, TotalSubscriptionsCount - ActiveSubscriptions - ExpiredSubscriptions);
        public int TotalSubscriptionsCount { get; set; }

        public List<LowStockProductVM> LowStockProducts { get; set; } = new();
        public List<RecentOrderVM> RecentOrders { get; set; } = new();

        public List<string> RevenueMonthLabels { get; set; } = new();
        public List<int> OrdersMonthValues { get; set; } = new();
        public List<decimal> RevenueMonthValues { get; set; } = new();
    }

    public class LowStockProductVM
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? MainImage { get; set; }
        public int Stock { get; set; }
        public decimal Price { get; set; }
    }

    public class RecentOrderVM
    {
        public int Id { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public DateTime OrderDate { get; set; }
        public decimal TotalPrice { get; set; }
        public bool Status { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public int ItemsCount { get; set; }
    }
}
