using CustomerEntity = GymHub.Models.Customer;

namespace GymHub.ViewComponents
{
    /// <summary>
    /// Renders the live item counter for the customer's cart icon in the site header.
    /// The count covers packages, coaches and product quantities across every gym cart.
    /// </summary>
    public class CartBadgeViewComponent : ViewComponent
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IRepository<CustomerEntity> _customerRepository;
        private readonly IRepository<Cart> _cartRepository;

        public CartBadgeViewComponent(
            UserManager<ApplicationUser> userManager,
            IRepository<CustomerEntity> customerRepository,
            IRepository<Cart> cartRepository)
        {
            _userManager = userManager;
            _customerRepository = customerRepository;
            _cartRepository = cartRepository;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var user = HttpContext.User;
            if (user.Identity?.IsAuthenticated != true || !user.IsInRole(CD.CUSTOMER))
                return View(0);

            var userId = _userManager.GetUserId(user);
            if (string.IsNullOrEmpty(userId))
                return View(0);

            var customerId = await _customerRepository.Query(isTracked: false)
                .Where(c => c.UserId == userId)
                .Select(c => (int?)c.Id)
                .FirstOrDefaultAsync();

            if (!customerId.HasValue)
                return View(0);

            var id = customerId.Value;
            var carts = await _cartRepository.Query(c => c.CustomerId == id, isTracked: false)
                .Select(c => new
                {
                    Package = c.PackageId != null ? 1 : 0,
                    Coaches = c.CoachItems.Count(),
                    Products = c.CartProducts.Sum(cp => (int?)cp.Quantity) ?? 0
                })
                .ToListAsync();

            var count = carts.Sum(c => c.Package + c.Coaches + c.Products);
            return View(count);
        }
    }
}
