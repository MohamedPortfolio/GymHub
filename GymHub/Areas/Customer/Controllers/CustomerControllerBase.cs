using CustomerEntity = GymHub.Models.Customer;
namespace GymHub.Areas.Customer.Controllers
{
    [Area(CD.CUSTOMER_AREA)]
    [Authorize(Roles = CD.CUSTOMER)]
    public abstract class CustomerControllerBase : Controller
    {
        protected readonly UserManager<ApplicationUser> UserManager;
        protected readonly IRepository<CustomerEntity> CustomerRepository;
        protected readonly IRepository<Cart> CartRepository;

        protected CustomerControllerBase(
            UserManager<ApplicationUser> userManager,
            IRepository<CustomerEntity> customerRepository,
            IRepository<Cart> cartRepository)
        {
            UserManager = userManager;
            CustomerRepository = customerRepository;
            CartRepository = cartRepository;
        }

        protected async Task<CustomerEntity?> GetCurrentCustomerAsync()
        {
            var userId = UserManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return null;

            return await CustomerRepository.GetOneAsync(c => c.UserId == userId);
        }

        /// <summary>Returns the customer's separate cart for the given gym (if it exists).</summary>
        protected async Task<Cart?> GetCartForGymAsync(int customerId, int gymId, bool tracked = true)
        {
            return await CartRepository.GetOneAsync(
                c => c.CustomerId == customerId && c.GymId == gymId,
                isTracked: tracked);
        }

        /// <summary>
        /// Each gym has its own cart per customer, so a customer can shop in several gyms at once.
        /// </summary>
        protected async Task<Cart> GetOrCreateCartAsync(int customerId, int gymId)
        {
            var cart = await CartRepository.GetOneAsync(c => c.CustomerId == customerId && c.GymId == gymId);
            if (cart != null)
                return cart;

            cart = new Cart { CustomerId = customerId, GymId = gymId };
            await CartRepository.AddAsync(cart);
            try
            {
                await CartRepository.CommitAsync();
                return cart;
            }
            catch (DbUpdateException)
            {
                // A parallel request may have created the same per-gym cart first.
                var existing = await CartRepository.GetOneAsync(c => c.CustomerId == customerId && c.GymId == gymId);
                if (existing != null)
                    return existing;
                throw;
            }
        }

        /// <summary>Removes a cart row when it no longer holds any package, coach or product.</summary>
        protected async Task DeleteCartIfEmptyAsync(int cartId)
        {
            var trackedCart = await CartRepository.GetOneAsync(
                c => c.Id == cartId && c.PackageId == null && !c.CartProducts.Any() && !c.CoachItems.Any());
            if (trackedCart == null)
                return;

            CartRepository.Remove(trackedCart);
            await CartRepository.CommitAsync();
        }

        protected IActionResult MissingCustomerProfile()
        {
            TempData["Error"] = "Your customer profile could not be found. Please contact support.";
            return RedirectToAction("Index", "Home", new { area = CD.CUSTOMER_AREA });
        }

        protected IActionResult RedirectToLocalOr(string? returnUrl, string action = "Index", string controller = "Cart")
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction(action, controller, new { area = CD.CUSTOMER_AREA });
        }
    }
}
