using GymHub.ViewModel.GymAdmin;
using GymHub.ViewModel.SuperAdmin;

namespace GymHub.Areas.GymAdmin.Controllers
{
    [Area(CD.GYMADMIN_AREA)]
    [Authorize(Roles = CD.GYM_ADMIN)]
    public class OrderController : Controller
    {
        private const int DefaultPageSize = 10;

        private readonly IRepository<Order> _orderRepository;
        private readonly IRepository<Gym> _gymRepository;
        private readonly UserManager<ApplicationUser> _userManager;

        public OrderController(
            IRepository<Order> orderRepository,
            IRepository<Gym> gymRepository,
            UserManager<ApplicationUser> userManager)
        {
            _orderRepository = orderRepository;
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
                return View(new PagedResult<OrderVM> { Page = page, PageSize = pageSize });
            }

            var query = _orderRepository.Query(isTracked: false)
                .Include(o => o.Customer)
                .Where(o => o.GymId == gym.Id)
                .OrderByDescending(o => o.OrderDate)
                .ThenByDescending(o => o.Id);

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            if (totalPages > 0 && page > totalPages) page = totalPages;

            var orders = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var items = orders.Select(o => new OrderVM
            {
                Id = o.Id,
                OrderDate = o.OrderDate,
                TotalPrice = o.TotalPrice,
                PaymentMethod = o.PaymentMethod,
                Status = o.Status,
                CustomerId = o.CustomerId,
                CustomerName = o.Customer != null ? $"{o.Customer.FName} {o.Customer.LName}" : "Not Found"
            }).ToList();

            ViewBag.Pager = new PagerVM
            {
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                Area = CD.GYMADMIN_AREA,
                Controller = "Order",
                Action = "Index"
            };

            return View(new PagedResult<OrderVM>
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

            var order = await _orderRepository.GetOneAsync(o => o.Id == id && o.GymId == gym.Id);
            if (order == null)
            {
                TempData["Error"] = "Order Not Found";
                return RedirectToAction(nameof(Index));
            }

            order.Status = !order.Status;
            _orderRepository.Update(order);
            await _orderRepository.CommitAsync();

            TempData["Successful"] = "Order Status Updated Successfully";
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

            var order = await _orderRepository.GetOneAsync(o => o.Id == id && o.GymId == gym.Id);
            if (order == null)
            {
                TempData["Error"] = "Order Not Found";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _orderRepository.Remove(order);
                await _orderRepository.CommitAsync();
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "Cannot delete this Order because it has related records.";
                return RedirectToAction(nameof(Index));
            }

            TempData["Successful"] = "Order Deleted Successfully";
            return RedirectToAction(nameof(Index));
        }
    }
}