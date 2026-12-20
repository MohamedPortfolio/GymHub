
using GymHub.Models;
using GymHub.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using System.Security.Claims;

namespace GymHub.Areas.GymAdmin.Controllers
{
    [Area("GymAdmin")]
    [Authorize(Roles = "GymAdmin")]
    public class OrderController : Controller
    {
        private readonly IRepository<Order> _orderRepository;
        private readonly IRepository<Gym> _gymRepository;

        public OrderController(
            IRepository<Order> orderRepository,
            IRepository<Gym> gymRepository)
        {
            _orderRepository = orderRepository;
            _gymRepository = gymRepository;
        }

        private async Task<Gym?> GetCurrentGymAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return null;

            return await _gymRepository.GetOneAsync(
                g => g.AdminUserId == userId,
                isTracked: false
            );
        }

        private async Task LoadCustomersAsync(
            int gymId,
            int? selectedCustomerId = null)
        {
            var orders = await _orderRepository.GetListAsync(
                o => o.GymId == gymId,
                new Expression<Func<Order, object>>[]
                {
                    o => o.Customer
                },
                isTracked: false
            );

            var customers = orders
                .Where(o => o.Customer != null)
                .Select(o => o.Customer)
                .DistinctBy(c => c.Id)
                .Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = $"{c.FName} {c.LName}",
                    Selected = c.Id == selectedCustomerId
                })
                .ToList();

            ViewBag.Customers = customers;
        }

        // GET: Index
        public async Task<IActionResult> Index()
        {
            var gym = await GetCurrentGymAsync();

            if (gym == null)
                return Forbid();

            var orders = await _orderRepository.GetListAsync(
                o => o.GymId == gym.Id,
                new Expression<Func<Order, object>>[]
                {
                    o => o.Customer
                },
                isTracked: false
            );

            return View(orders.OrderByDescending(o => o.OrderDate).ToList());
        }

        // GET: Details
        public async Task<IActionResult> Details(int id)
        {
            var gym = await GetCurrentGymAsync();

            if (gym == null)
                return Forbid();

            var order = await _orderRepository.Query(
                o => o.Id == id && o.GymId == gym.Id,
                new Expression<Func<Order, object>>[]
                {
                    o => o.Customer,
                    o => o.OrderProducts
                },
                isTracked: false
            )
            .Include(o => o.OrderProducts)
                .ThenInclude(op => op.Product)
            .FirstOrDefaultAsync();

            if (order == null)
                return NotFound();

            return View(order);
        }

        // GET: Create
        public async Task<IActionResult> Create()
        {
            var gym = await GetCurrentGymAsync();

            if (gym == null)
                return Forbid();

            await LoadCustomersAsync(gym.Id);

            ViewBag.PaymentMethods = new SelectList(
                Enum.GetValues<PaymentMethod>()
            );

            return View();
        }

        // POST: Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Order order)
        {
            var gym = await GetCurrentGymAsync();

            if (gym == null)
                return Forbid();

            ModelState.Remove(nameof(Order.Gym));
            ModelState.Remove(nameof(Order.Customer));
            ModelState.Remove(nameof(Order.OrderProducts));
            ModelState.Remove(nameof(Order.Subscription));
            ModelState.Remove(nameof(Order.CoachSubscription));

            var gymOrders = await _orderRepository.GetListAsync(
                o => o.GymId == gym.Id,
                isTracked: false
            );

            var validCustomer = gymOrders.Any(
                o => o.CustomerId == order.CustomerId
            );

            if (!validCustomer)
            {
                ModelState.AddModelError(
                    nameof(order.CustomerId),
                    "Please select a customer belonging to this gym."
                );
            }

            if (order.TotalPrice < 0)
            {
                ModelState.AddModelError(
                    nameof(order.TotalPrice),
                    "Total price cannot be negative."
                );
            }

            if (!ModelState.IsValid)
            {
                await LoadCustomersAsync(gym.Id, order.CustomerId);

                ViewBag.PaymentMethods = new SelectList(
                    Enum.GetValues<PaymentMethod>(),
                    order.PaymentMethod
                );

                return View(order);
            }

            order.GymId = gym.Id;
            order.OrderDate = DateTime.Now;

            await _orderRepository.AddAsync(order);
            await _orderRepository.CommitAsync();

            TempData["Successful"] = "Order created successfully.";

            return RedirectToAction(nameof(Index));
        }

        // GET: Edit
        public async Task<IActionResult> Edit(int id)
        {
            var gym = await GetCurrentGymAsync();

            if (gym == null)
                return Forbid();

            var order = await _orderRepository.GetOneAsync(
                o => o.Id == id && o.GymId == gym.Id
            );

            if (order == null)
                return NotFound();

            await LoadCustomersAsync(gym.Id, order.CustomerId);

            ViewBag.PaymentMethods = new SelectList(
                Enum.GetValues<PaymentMethod>(),
                order.PaymentMethod
            );

            return View(order);
        }

        // POST: Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Order order)
        {
            if (id != order.Id)
                return BadRequest();

            var gym = await GetCurrentGymAsync();

            if (gym == null)
                return Forbid();

            var existingOrder = await _orderRepository.GetOneAsync(
                o => o.Id == id && o.GymId == gym.Id
            );

            if (existingOrder == null)
                return NotFound();

            ModelState.Remove(nameof(Order.Gym));
            ModelState.Remove(nameof(Order.Customer));
            ModelState.Remove(nameof(Order.OrderProducts));
            ModelState.Remove(nameof(Order.Subscription));
            ModelState.Remove(nameof(Order.CoachSubscription));

            var gymOrders = await _orderRepository.GetListAsync(
                o => o.GymId == gym.Id && o.Id != id,
                isTracked: false
            );

            var validCustomer =
                order.CustomerId == existingOrder.CustomerId ||
                gymOrders.Any(o => o.CustomerId == order.CustomerId);

            if (!validCustomer)
            {
                ModelState.AddModelError(
                    nameof(order.CustomerId),
                    "Please select a customer belonging to this gym."
                );
            }

            if (order.TotalPrice < 0)
            {
                ModelState.AddModelError(
                    nameof(order.TotalPrice),
                    "Total price cannot be negative."
                );
            }

            if (!ModelState.IsValid)
            {
                await LoadCustomersAsync(gym.Id, order.CustomerId);

                ViewBag.PaymentMethods = new SelectList(
                    Enum.GetValues<PaymentMethod>(),
                    order.PaymentMethod
                );

                return View(order);
            }

            existingOrder.CustomerId = order.CustomerId;
            existingOrder.TotalPrice = order.TotalPrice;
            existingOrder.PaymentMethod = order.PaymentMethod;
            existingOrder.Status = order.Status;

            _orderRepository.Update(existingOrder);
            await _orderRepository.CommitAsync();

            TempData["Successful"] = "Order updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // GET: Delete
        public async Task<IActionResult> Delete(int id)
        {
            var gym = await GetCurrentGymAsync();

            if (gym == null)
                return Forbid();

            var order = await _orderRepository.GetOneAsync(
                o => o.Id == id && o.GymId == gym.Id,
                new Expression<Func<Order, object>>[]
                {
                    o => o.Customer
                },
                isTracked: false
            );

            if (order == null)
                return NotFound();

            return View(order);
        }

        // POST: Delete
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var gym = await GetCurrentGymAsync();

            if (gym == null)
                return Forbid();

            var order = await _orderRepository.GetOneAsync(
                o => o.Id == id && o.GymId == gym.Id
            );

            if (order == null)
                return NotFound();

            try
            {
                _orderRepository.Remove(order);
                await _orderRepository.CommitAsync();

                TempData["Successful"] = "Order deleted successfully.";
            }
            catch (DbUpdateException)
            {
                TempData["Error"] =
                    "Cannot delete this order because it is linked to other records.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
