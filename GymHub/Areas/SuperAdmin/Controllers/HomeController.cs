using GymHub.Data;
using GymHub.ViewModel.SuperAdmin;
using static GymHub.ViewModel.SuperAdmin.DashboardVM;

namespace GymHub.Areas.SuperAdmin.Controllers
{
    [Area(CD.SUPERADMIN_AREA)]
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
        private readonly ApplicationDbContext _context;

        public HomeController(
            UserManager<ApplicationUser> userManager,
            IRepository<Gym> gymRepository,
            IRepository<Models.Customer> customerRepository,
            IRepository<Coach> coachRepository,
            IRepository<Product> productRepository,
            IRepository<Subscription> subscriptionRepository,
            IRepository<Order> orderRepository,
            IRepository<Category> categoryRepository,
            IRepository<Brand> brandRepository,
            ApplicationDbContext context)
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
            _context = context;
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
            dashboardVM.ActiveSubscriptions = await _subscriptionRepository.CountAsync(
                s => s.Status && s.EndDate >= DateTime.UtcNow);
            dashboardVM.TotalOrders = await _orderRepository.CountAsync();
            dashboardVM.TotalCategories = await _categoryRepository.CountAsync();
            dashboardVM.TotalBrands = await _brandRepository.CountAsync();

            // Role counts in a single grouped query instead of loading users four times.
            var roleCounts = await (
                from userRole in _context.UserRoles
                join role in _context.Roles on userRole.RoleId equals role.Id
                where role.Name != null
                group userRole by role.Name into roleGroup
                select new { Role = roleGroup.Key!, Count = roleGroup.Count() })
                .ToListAsync();

            int CountRole(string roleName) =>
                roleCounts.FirstOrDefault(r => r.Role == roleName)?.Count ?? 0;

            dashboardVM.SuperAdminsCount = CountRole(CD.SUPER_ADMIN);
            dashboardVM.GymAdminsCount = CountRole(CD.GYM_ADMIN);
            dashboardVM.CustomersCount = CountRole(CD.CUSTOMER);
            dashboardVM.EmployeesCount = CountRole(CD.EMPLOYEE);

            // Top 5 Gyms by Rating: aggregate in the database instead of loading all gyms and reviews.
            var topGyms = await _gymRepository.Query()
                .AsNoTracking()
                .OrderByDescending(g => g.Reviews.Any() ? g.Reviews.Average(r => (double)r.Stars) : 0d)
                .ThenByDescending(g => g.Reviews.Count())
                .Take(5)
                .Select(g => new
                {
                    g.Name,
                    ReviewsCount = g.Reviews.Count(),
                    AverageRating = g.Reviews.Any() ? g.Reviews.Average(r => (double)r.Stars) : 0d
                })
                .ToListAsync();

            dashboardVM.TopRatedGyms = topGyms
                .Select(g => new TopGymVM
                {
                    Name = g.Name,
                    AverageRating = Math.Round(g.AverageRating, 1),
                    ReviewsCount = g.ReviewsCount
                })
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
