using CustomerEntity = GymHub.Models.Customer;
using GymHub.ViewModel.Customer;

namespace GymHub.Areas.Customer.Controllers
{
    [Area(CD.CUSTOMER_AREA)]
    [Authorize(Roles = CD.CUSTOMER)]
    public class SubscriptionsController : CustomerControllerBase
    {
        private readonly IRepository<Subscription> _subscriptionRepository;
        private readonly IRepository<CoachSubscription> _coachSubscriptionRepository;

        public SubscriptionsController(
            UserManager<ApplicationUser> userManager,
            IRepository<CustomerEntity> customerRepository,
            IRepository<Cart> cartRepository,
            IRepository<Subscription> subscriptionRepository,
            IRepository<CoachSubscription> coachSubscriptionRepository)
            : base(userManager, customerRepository, cartRepository)
        {
            _subscriptionRepository = subscriptionRepository;
            _coachSubscriptionRepository = coachSubscriptionRepository;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var customer = await GetCurrentCustomerAsync();
            if (customer == null)
                return MissingCustomerProfile();

            var gymSubscriptions = await _subscriptionRepository.Query(s => s.CustomerId == customer.Id, isTracked: false)
                .Include(s => s.Package).ThenInclude(p => p.Section).ThenInclude(sec => sec.Gym)
                .AsNoTracking()
                .OrderByDescending(s => s.StartDate)
                .ThenByDescending(s => s.Id)
                .ToListAsync();

            var coachSubscriptions = await _coachSubscriptionRepository.Query(cs => cs.CustomerId == customer.Id, isTracked: false)
                .Include(cs => cs.Coach).ThenInclude(c => c.Section).ThenInclude(sec => sec.Gym)
                .AsNoTracking()
                .OrderByDescending(cs => cs.StartDate)
                .ThenByDescending(cs => cs.Id)
                .ToListAsync();

            var groups = new Dictionary<int, (int? GymId, string GymName, GymSubscriptionGroupVM Group)>();

            GymSubscriptionGroupVM GetGroup(int? gymId, string gymName)
            {
                var key = gymId ?? 0;
                if (!groups.TryGetValue(key, out var entry))
                {
                    entry = (gymId, gymName, new GymSubscriptionGroupVM
                    {
                        GymId = gymId ?? 0,
                        GymName = gymName
                    });
                    groups[key] = entry;
                }
                return entry.Group;
            }

            foreach (var s in gymSubscriptions)
            {
                var gym = s.Package?.Section?.Gym;
                var group = GetGroup(gym?.Id, gym?.Name ?? "Gym");
                group.Packages.Add(new SubscriptionCardVM
                {
                    Id = s.Id,
                    GymId = gym?.Id ?? 0,
                    Title = s.Package?.Title ?? "Package",
                    GymName = gym?.Name ?? "Gym",
                    SectionName = s.Package?.Section?.Name ?? string.Empty,
                    Price = s.Price,
                    StartDate = s.StartDate,
                    EndDate = s.EndDate,
                    Status = s.Status
                });
            }

            foreach (var cs in coachSubscriptions)
            {
                var gym = cs.Coach?.Section?.Gym;
                var group = GetGroup(gym?.Id, gym?.Name ?? "Gym");
                group.Coaches.Add(new SubscriptionCardVM
                {
                    Id = cs.Id,
                    GymId = gym?.Id ?? 0,
                    Title = cs.Coach != null ? $"{cs.Coach.FName} {cs.Coach.LName}".Trim() : "Coach",
                    GymName = gym?.Name ?? "Gym",
                    SectionName = cs.Coach?.Section?.Name ?? string.Empty,
                    Price = cs.Price,
                    StartDate = cs.StartDate,
                    EndDate = cs.EndDate,
                    Status = cs.Status
                });
            }

            var vm = new SubscriptionsVM
            {
                Groups = groups.Values
                    .Select(g => g.Group)
                    .OrderByDescending(g => g.ActiveCount)
                    .ThenBy(g => g.GymName)
                    .ToList()
            };

            return View(vm);
        }
    }
}
