using CustomerEntity = GymHub.Models.Customer;
using GymHub.ViewModel.Customer;

namespace GymHub.Areas.Customer.Controllers
{
    [Area(CD.CUSTOMER_AREA)]
    [Authorize(Roles = CD.CUSTOMER)]
    public class ReviewsController : CustomerControllerBase
    {
        private readonly IRepository<Review> _reviewRepository;
        private readonly IRepository<Gym> _gymRepository;

        public ReviewsController(
            UserManager<ApplicationUser> userManager,
            IRepository<CustomerEntity> customerRepository,
            IRepository<Cart> cartRepository,
            IRepository<Review> reviewRepository,
            IRepository<Gym> gymRepository)
            : base(userManager, customerRepository, cartRepository)
        {
            _reviewRepository = reviewRepository;
            _gymRepository = gymRepository;
        }

        [HttpPost]
        public async Task<IActionResult> Save(ReviewFormVM form)
        {
            var customer = await GetCurrentCustomerAsync();
            if (customer == null)
                return MissingCustomerProfile();

            if (!await _gymRepository.AnyAsync(g => g.Id == form.GymId))
            {
                TempData["Error"] = "Gym not found.";
                return RedirectToAction("Index", "Home", new { area = CD.CUSTOMER_AREA });
            }

            var comment = string.IsNullOrWhiteSpace(form.Comment) ? null : form.Comment.Trim();
            if (comment is { Length: > 500 })
                ModelState.AddModelError(nameof(form.Comment), "Comment cannot exceed 500 characters.");

            if (!ModelState.IsValid)
            {
                var error = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m));

                TempData["Error"] = error ?? "Please provide a valid rating and comment.";
                return RedirectToAction("Details", "Home", new { area = CD.CUSTOMER_AREA, id = form.GymId }, fragment: "reviews");
            }

            // One review per customer per gym: save acts as add or update.
            var existing = await _reviewRepository.GetOneAsync(
                r => r.GymId == form.GymId && r.CustomerId == customer.Id);

            if (existing == null)
            {
                await _reviewRepository.AddAsync(new Review
                {
                    GymId = form.GymId,
                    CustomerId = customer.Id,
                    Stars = form.Stars,
                    Comment = comment,
                    Status = true,
                    CreatedAt = DateTime.UtcNow
                });
                TempData["Successful"] = "Thanks for your review!";
            }
            else
            {
                existing.Stars = form.Stars;
                existing.Comment = comment;
                existing.Status = true;
                existing.CreatedAt = DateTime.UtcNow;
                TempData["Successful"] = "Your review has been updated.";
            }

            await _reviewRepository.CommitAsync();

            return RedirectToAction("Details", "Home", new { area = CD.CUSTOMER_AREA, id = form.GymId }, fragment: "reviews");
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id, int gymId)
        {
            var customer = await GetCurrentCustomerAsync();
            if (customer == null)
                return MissingCustomerProfile();

            var review = await _reviewRepository.GetOneAsync(r => r.Id == id && r.CustomerId == customer.Id);
            if (review == null)
            {
                TempData["Error"] = "Review not found.";
                return RedirectToAction("Details", "Home", new { area = CD.CUSTOMER_AREA, id = gymId }, fragment: "reviews");
            }

            var targetGymId = review.GymId;
            _reviewRepository.Remove(review);
            await _reviewRepository.CommitAsync();

            TempData["Successful"] = "Your review has been deleted.";
            return RedirectToAction("Details", "Home", new { area = CD.CUSTOMER_AREA, id = targetGymId }, fragment: "reviews");
        }
    }
}
