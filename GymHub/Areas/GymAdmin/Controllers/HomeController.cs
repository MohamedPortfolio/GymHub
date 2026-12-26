using System.Globalization;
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
        private readonly IRepository<CoachSubscription> _coachSubscriptionRepository;
        private readonly UserManager<ApplicationUser> _userManager;

        public HomeController(
            IRepository<Gym> gymRepository,
            IRepository<Section> sectionRepository,
            IRepository<Package> packageRepository,
            IRepository<Coach> coachRepository,
            IRepository<Product> productRepository,
            IRepository<Order> orderRepository,
            IRepository<Subscription> subscriptionRepository,
            IRepository<CoachSubscription> coachSubscriptionRepository,
            UserManager<ApplicationUser> userManager)
        {
            _gymRepository = gymRepository;
            _sectionRepository = sectionRepository;
            _packageRepository = packageRepository;
            _coachRepository = coachRepository;
            _productRepository = productRepository;
            _orderRepository = orderRepository;
            _subscriptionRepository = subscriptionRepository;
            _coachSubscriptionRepository = coachSubscriptionRepository;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var gym = await _gymRepository.GetOneAsync(g => g.AdminUserId == userId, isTracked: false);

            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return View(new GymDashboardVM());
            }

            var now = DateTime.UtcNow;
            var vm = new GymDashboardVM
            {
                GymName = gym.Name,
                TotalSections = await _sectionRepository.CountAsync(s => s.GymId == gym.Id),
                TotalPackages = await _packageRepository.CountAsync(p => p.Section.GymId == gym.Id),
                TotalCoaches = await _coachRepository.CountAsync(c => c.Section.GymId == gym.Id),
                TotalProducts = await _productRepository.CountAsync(p => p.GymId == gym.Id)
            };

            // Orders of this gym (with lines to count items).
            var orders = await _orderRepository.Query(o => o.GymId == gym.Id, isTracked: false)
                .Include(o => o.Customer)
                .Include(o => o.OrderProducts)
                .AsSplitQuery()
                .AsNoTracking()
                .OrderByDescending(o => o.OrderDate)
                .ThenByDescending(o => o.Id)
                .ToListAsync();

            vm.TotalOrders = orders.Count;
            vm.CompletedOrders = orders.Count(o => o.Status);
            vm.PendingOrders = orders.Count(o => !o.Status);
            vm.TotalRevenue = orders.Where(o => o.Status).Sum(o => o.TotalPrice);

            vm.RecentOrders = orders.Take(6).Select(o => new RecentOrderVM
            {
                Id = o.Id,
                CustomerName = o.Customer != null
                    ? $"{o.Customer.FName} {o.Customer.LName}".Trim()
                    : "Customer",
                OrderDate = o.OrderDate,
                TotalPrice = o.TotalPrice,
                Status = o.Status,
                PaymentMethod = o.PaymentMethod.ToString(),
                ItemsCount = o.OrderProducts.Count
                    + (o.Subscription != null ? 1 : 0)
            }).ToList();

            // Subscriptions of this gym.
            var packageSubs = await _subscriptionRepository.Query(
                    s => s.Package.Section.GymId == gym.Id, isTracked: false)
                .AsNoTracking()
                .ToListAsync();

            vm.TotalSubscriptionsCount = packageSubs.Count;
            vm.ActiveSubscriptions = packageSubs.Count(s => s.Status && s.EndDate >= now);
            vm.ExpiredSubscriptions = packageSubs.Count(s => s.Status && s.EndDate < now);

            var coachSubs = await _coachSubscriptionRepository.Query(
                    cs => cs.Coach.Section.GymId == gym.Id, isTracked: false)
                .AsNoTracking()
                .ToListAsync();

            vm.TotalCoachSubscriptions = coachSubs.Count;
            vm.ActiveCoachSubscriptions = coachSubs.Count(cs => cs.Status && cs.EndDate >= now);

            // Low stock products.
            vm.LowStockProducts = await _productRepository.Query(
                    p => p.GymId == gym.Id && p.Stock <= 5, isTracked: false)
                .OrderBy(p => p.Stock)
                .ThenBy(p => p.Name)
                .Take(6)
                .Select(p => new LowStockProductVM
                {
                    Id = p.Id,
                    Name = p.Name,
                    MainImage = p.MainImage,
                    Stock = p.Stock,
                    Price = p.Price
                })
                .ToListAsync();

            // Last 6 months of orders / completed revenue.
            var months = Enumerable.Range(0, 6)
                .Select(i => new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-5 + i))
                .ToList();

            foreach (var month in months)
            {
                var monthOrders = orders
                    .Where(o => o.OrderDate.Year == month.Year && o.OrderDate.Month == month.Month)
                    .ToList();

                vm.RevenueMonthLabels.Add(month.ToString("MMM yyyy", CultureInfo.InvariantCulture));
                vm.OrdersMonthValues.Add(monthOrders.Count);
                vm.RevenueMonthValues.Add(monthOrders.Where(o => o.Status).Sum(o => o.TotalPrice));
            }

            return View(vm);
        }
    }
}
