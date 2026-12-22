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
    }
}
