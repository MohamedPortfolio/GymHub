using Microsoft.AspNetCore.Mvc.Rendering;

namespace GymHub.ViewModel.GymAdmin
{
    public class OrderVM
    {
        public int Id { get; set; }

        public DateTime OrderDate { get; set; } = DateTime.Now;

        [Required]
        [Range(0, 999999)]
        public decimal TotalPrice { get; set; }

        [Required]
        public PaymentMethod PaymentMethod { get; set; }

        public bool Status { get; set; } = true;

        [Required]
        public int CustomerId { get; set; }
        public string? CustomerName { get; set; }

    }
}
