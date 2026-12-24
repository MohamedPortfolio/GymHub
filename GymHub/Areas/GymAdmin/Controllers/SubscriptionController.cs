using GymHub.ViewModel.GymAdmin;
using GymHub.ViewModel.SuperAdmin;

namespace GymHub.Areas.GymAdmin.Controllers
{
    [Area(CD.GYMADMIN_AREA)]
    [Authorize(Roles = CD.GYM_ADMIN)]
    public class SubscriptionController : Controller
    {
        private const int DefaultPageSize = 10;

        private readonly IRepository<Subscription> _subscriptionRepository;
        private readonly IRepository<Gym> _gymRepository;
        private readonly UserManager<ApplicationUser> _userManager;

        public SubscriptionController(
            IRepository<Subscription> subscriptionRepository,
            IRepository<Gym> gymRepository,
            UserManager<ApplicationUser> userManager)
        {
            _subscriptionRepository = subscriptionRepository;
            _gymRepository = gymRepository;
            _userManager = userManager;
        }

        private async Task<Gym?> GetCurrentGymAsync()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return null;

            return await _gymRepository.GetOneAsync(g => g.AdminUserId == userId);
        }

        [HttpGet]
        public async Task<IActionResult> Index(int page = 1, int pageSize = DefaultPageSize)
        {
            if (page < 1) page = 1;
            if (pageSize < 5 || pageSize > 100) pageSize = DefaultPageSize;

            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return View(new PagedResult<SubscriptionVM> { Page = page, PageSize = pageSize });
            }

            var query = _subscriptionRepository.Query(isTracked: false)
                .Include(s => s.Customer)
                .Include(s => s.Package)
                .Where(s => s.Package.Section.GymId == gym.Id)
                .OrderByDescending(s => s.StartDate)
                .ThenByDescending(s => s.Id);

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            if (totalPages > 0 && page > totalPages) page = totalPages;

            var subscriptions = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var items = subscriptions.Select(s => new SubscriptionVM
            {
                Id = s.Id,
                Price = s.Price,
                StartDate = s.StartDate,
                EndDate = s.EndDate,
                Status = s.Status,
                CustomerId = s.CustomerId,
                CustomerName = s.Customer != null ? $"{s.Customer.FName} {s.Customer.LName}" : "Not Found",
                PackageId = s.PackageId,
                PackageTitle = s.Package != null ? s.Package.Title : "Not Found",
                OrderId = s.OrderId
            }).ToList();

            ViewBag.Pager = new PagerVM
            {
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                Area = CD.GYMADMIN_AREA,
                Controller = "Subscription",
                Action = "Index"
            };

            return View(new PagedResult<SubscriptionVM>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            });
        }

        [HttpPost]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return RedirectToAction(nameof(Index));
            }

            var subscription = await _subscriptionRepository.GetOneAsync(
                s => s.Id == id && s.Package.Section.GymId == gym.Id);

            if (subscription == null)
            {
                TempData["Error"] = "Subscription Not Found";
                return RedirectToAction(nameof(Index));
            }

            subscription.Status = !subscription.Status;
            _subscriptionRepository.Update(subscription);
            await _subscriptionRepository.CommitAsync();

            TempData["Successful"] = "Subscription Status Updated Successfully";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return RedirectToAction(nameof(Index));
            }

            var subscription = await _subscriptionRepository.GetOneAsync(
                s => s.Id == id && s.Package.Section.GymId == gym.Id);

            if (subscription == null)
            {
                TempData["Error"] = "Subscription Not Found";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _subscriptionRepository.Remove(subscription);
                await _subscriptionRepository.CommitAsync();
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "Cannot delete this Subscription because it has related records.";
                return RedirectToAction(nameof(Index));
            }

            TempData["Successful"] = "Subscription Deleted Successfully";
            return RedirectToAction(nameof(Index));
        }
    }
}