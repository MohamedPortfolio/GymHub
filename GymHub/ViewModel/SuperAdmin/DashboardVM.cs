namespace GymHub.ViewModel.SuperAdmin
{
    public class DashboardVM
    {

        // Main KPI Cards
        public int TotalUsers { get; set; }
        public int TotalGyms { get; set; }
        public int TotalCustomers { get; set; }
        public int TotalCoaches { get; set; }
        public int TotalProducts { get; set; }
        public int ActiveSubscriptions { get; set; }
        public int TotalOrders { get; set; }
        public int TotalCategories { get; set; }
        public int TotalBrands { get; set; }

        // Top Rated Gym Highlight
        public string TopRatedGymName { get; set; } = string.Empty;
        public double TopRatedGymRating { get; set; }

        // Users by Role (For Pie / Doughnut Chart)
        public int SuperAdminsCount { get; set; }
        public int GymAdminsCount { get; set; }
        public int CustomersCount { get; set; }
        public int EmployeesCount { get; set; }

        // Top 5 Gyms by Rating (For Quick Table)
        public List<TopGymVM> TopRatedGyms { get; set; } = new();


        public class TopGymVM
        {
            public string Name { get; set; } = string.Empty;
            public double AverageRating { get; set; }
            public int ReviewsCount { get; set; }
        }
    }
}

