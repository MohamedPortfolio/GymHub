using GymHub.ViewModel.GymAdmin;

namespace GymHub.Areas.GymAdmin.Controllers
{
    [Area(CD.GYMADMIN_AREA)]
    [Authorize(Roles = CD.GYM_ADMIN)]
    public class SubscriptionController : Controller
    {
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
        public async Task<IActionResult> Index()
        {
            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return View(new List<SubscriptionVM>());
            }

            var subscriptions = await _subscriptionRepository.GetListAsync(
                s => s.Package.Section.GymId == gym.Id,
                includes: [s => s.Customer, s => s.Package]);

            var subscriptionVM = subscriptions.Select(s => new SubscriptionVM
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

            return View(subscriptionVM);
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