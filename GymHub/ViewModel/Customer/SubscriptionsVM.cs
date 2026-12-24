namespace GymHub.ViewModel.Customer
{
    public class SubscriptionsVM
    {
        /// <summary>Subscriptions grouped per gym so a customer can follow every gym separately.</summary>
        public List<GymSubscriptionGroupVM> Groups { get; set; } = new();

        public bool IsEmpty => Groups.Count == 0;
        public int GymsCount => Groups.Count;
        public int PackagesCount => Groups.Sum(g => g.Packages.Count);
        public int CoachesCount => Groups.Sum(g => g.Coaches.Count);
        public int ActiveCount => Groups.Sum(g => g.ActiveCount);
    }

    public class GymSubscriptionGroupVM
    {
        public int GymId { get; set; }
        public string GymName { get; set; } = string.Empty;
        public List<SubscriptionCardVM> Packages { get; set; } = new();
        public List<SubscriptionCardVM> Coaches { get; set; } = new();

        public int ActiveCount =>
            Packages.Count(p => p.State == "Active") + Coaches.Count(c => c.State == "Active");

        public int TotalCount => Packages.Count + Coaches.Count;

        public decimal TotalValue => Packages.Sum(p => p.Price) + Coaches.Sum(c => c.Price);
    }

    public class SubscriptionCardVM
    {
        public int Id { get; set; }
        public int GymId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string GymName { get; set; } = string.Empty;
        public string SectionName { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public bool Status { get; set; }

        public string State
        {
            get
            {
                if (!Status) return "Pending / Cancelled";
                return EndDate < DateTime.UtcNow ? "Expired" : "Active";
            }
        }

        public string BadgeClass => State switch
        {
            "Active" => "bg-success bg-opacity-25 text-success border border-success border-opacity-25",
            "Expired" => "bg-warning bg-opacity-25 text-warning border border-warning border-opacity-25",
            _ => "bg-secondary bg-opacity-25 text-secondary border border-secondary border-opacity-25"
        };

        public int DaysRemaining => State == "Active"
            ? Math.Max(0, (int)Math.Ceiling((EndDate - DateTime.UtcNow).TotalDays))
            : 0;
    }
}
