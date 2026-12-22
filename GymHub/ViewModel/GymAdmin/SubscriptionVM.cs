using Microsoft.AspNetCore.Mvc.Rendering;

namespace GymHub.ViewModel.GymAdmin
{
    public class SubscriptionVM
    {
        public int Id { get; set; }

        [Required]
        [Range(0, 999999)]
        public decimal Price { get; set; }

        [Required]
        public DateTime StartDate { get; set; } = DateTime.Today;

        [Required]
        public DateTime EndDate { get; set; } = DateTime.Today.AddMonths(1);

        public bool Status { get; set; } = true;

        [Required]
        public int CustomerId { get; set; }
        public string? CustomerName { get; set; }

        [Required]
        public int PackageId { get; set; }
        public string? PackageTitle { get; set; }

        public int? OrderId { get; set; }
    }
}
