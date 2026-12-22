using GymHub.ViewModel.GymAdmin;

namespace GymHub.Areas.GymAdmin.Controllers
{
    [Area(CD.GYMADMIN_AREA)]
    [Authorize(Roles = CD.GYM_ADMIN)]
    public class HomeController : Controller
    {
        private readonly IRepository<Gym> _gymRepository;
        private readonly IRepository<Section> _sectionRepository;
        private readonly IRepository<Package> _packageRepository;
        private readonly IRepository<Coach> _coachRepository;
        private readonly IRepository<Product> _productRepository;
        private readonly IRepository<Order> _orderRepository;
        private readonly IRepository<Subscription> _subscriptionRepository;
        private readonly UserManager<ApplicationUser> _userManager;

        public HomeController(
            IRepository<Gym> gymRepository,
            IRepository<Section> sectionRepository,
            IRepository<Package> packageRepository,
            IRepository<Coach> coachRepository,
            IRepository<Product> productRepository,
            IRepository<Order> orderRepository,
            IRepository<Subscription> subscriptionRepository,
            UserManager<ApplicationUser> userManager)
        {
            _gymRepository = gymRepository;
            _sectionRepository = sectionRepository;
            _packageRepository = packageRepository;
            _coachRepository = coachRepository;
            _productRepository = productRepository;
            _orderRepository = orderRepository;
            _subscriptionRepository = subscriptionRepository;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var gym = await _gymRepository.GetOneAsync(g => g.AdminUserId == userId);

            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return View(new GymDashboardVM());
            }

            var sections = await _sectionRepository.GetListAsync(s => s.GymId == gym.Id);
            var packages = await _packageRepository.GetListAsync(p => p.Section.GymId == gym.Id);
            var coaches = await _coachRepository.GetListAsync(c => c.Section.GymId == gym.Id);
            var products = await _productRepository.GetListAsync(p => p.GymId == gym.Id);
            var orders = await _orderRepository.GetListAsync(o => o.GymId == gym.Id);
            var activeSubscriptions = await _subscriptionRepository.GetListAsync(
                s => s.Package.Section.GymId == gym.Id && s.Status);

            var vm = new GymDashboardVM
            {
                GymName = gym.Name,
                TotalSections = sections.Count(),
                TotalPackages = packages.Count(),
                TotalCoaches = coaches.Count(),
                TotalProducts = products.Count(),
                TotalOrders = orders.Count(),
                ActiveSubscriptions = activeSubscriptions.Count()
            };

            return View(vm);
        }
    }
}