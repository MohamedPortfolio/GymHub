using GymHub.Repositories;
using Microsoft.AspNetCore.Authorization;
using static GymHub.ViewModel.DashboardVM;

namespace GymHub.Areas.SuperAdmin.Controllers
{
    [Area(CD.SUPER_ADMIN)]
    [Authorize(Roles = CD.SUPER_ADMIN)]
    public class HomeController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IRepository<Gym> _gymRepository;
        private readonly IRepository<Models.Customer> _customerRepository;
        private readonly IRepository<Coach> _coachRepository;
        private readonly IRepository<Product> _productRepository;
        private readonly IRepository<Subscription> _subscriptionRepository;
        private readonly IRepository<Order> _orderRepository;
        private readonly IRepository<Category> _categoryRepository;
        private readonly IRepository<Brand> _brandRepository;

        public HomeController(
            UserManager<ApplicationUser> userManager,
            IRepository<Gym> gymRepository,
            IRepository<Models.Customer> customerRepository,
            IRepository<Coach> coachRepository,
            IRepository<Product> productRepository,
            IRepository<Subscription> subscriptionRepository,
            IRepository<Order> orderRepository,
            IRepository<Category> categoryRepository,
            IRepository<Brand> brandRepository)
        {
            _userManager = userManager;
            _gymRepository = gymRepository;
            _customerRepository = customerRepository;
            _coachRepository = coachRepository;
            _productRepository = productRepository;
            _subscriptionRepository = subscriptionRepository;
            _orderRepository = orderRepository;
            _categoryRepository = categoryRepository;
            _brandRepository = brandRepository;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var dashboardVM = new DashboardVM();

            dashboardVM.TotalUsers = await _userManager.Users.CountAsync();
            dashboardVM.TotalGyms = await _gymRepository.CountAsync();
            dashboardVM.TotalCustomers = await _customerRepository.CountAsync();
            dashboardVM.TotalCoaches = await _coachRepository.CountAsync();
            dashboardVM.TotalProducts = await _productRepository.CountAsync();
            dashboardVM.ActiveSubscriptions = await _subscriptionRepository.CountAsync(s => s.EndDate >= DateTime.UtcNow);
            dashboardVM.TotalOrders = await _orderRepository.CountAsync();
            dashboardVM.TotalCategories = await _categoryRepository.CountAsync();
            dashboardVM.TotalBrands = await _brandRepository.CountAsync();

            // Roles counts (Doughnut Chart)
            dashboardVM.SuperAdminsCount = (await _userManager.GetUsersInRoleAsync(CD.SUPER_ADMIN)).Count;
            dashboardVM.GymAdminsCount = (await _userManager.GetUsersInRoleAsync(CD.GYM_ADMIN)).Count;
            dashboardVM.CustomersCount = (await _userManager.GetUsersInRoleAsync(CD.CUSTOMER)).Count;
            dashboardVM.EmployeesCount = (await _userManager.GetUsersInRoleAsync(CD.EMPLOYEE)).Count;


            // Top 5 Gyms by Rating
            var gymsWithReviews = await _gymRepository.GetListAsync(
                includes: [g => g.Reviews],
                isTracked: false
            );

            dashboardVM.TopRatedGyms = gymsWithReviews
                .Select(g => new TopGymVM
                {
                    Name = g.Name,
                    AverageRating = g.Reviews.Any() ? Math.Round(g.Reviews.Average(r => r.Stars), 1) : 0,
                    ReviewsCount = g.Reviews.Count
                })
                .OrderByDescending(g => g.AverageRating)
                .ThenByDescending(g => g.ReviewsCount)
                .Take(5)
                .ToList();

            var bestGym = dashboardVM.TopRatedGyms.FirstOrDefault();
            if (bestGym is not null)
            {
                dashboardVM.TopRatedGymName = bestGym.Name;
                dashboardVM.TopRatedGymRating = bestGym.AverageRating;
            }

            return View(dashboardVM);
        }
    }
}
