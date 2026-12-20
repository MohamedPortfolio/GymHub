
using GymHub.Models;
using GymHub.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using System.Security.Claims;

namespace GymHub.Areas.GymAdmin.Controllers;
using Customer = GymHub.Models.Customer;

[Area("GymAdmin")]
[Authorize(Roles = "GymAdmin")]
public class SubscriptionController : Controller
{
    private readonly IRepository<Subscription> _subscriptionRepo;
    private readonly IRepository<Customer> _customerRepo;
    private readonly IRepository<Package> _packageRepo;
    private readonly IRepository<Order> _orderRepo;
    private readonly IRepository<Gym> _gymRepo;

    public SubscriptionController(
        IRepository<Subscription> subscriptionRepo,
        IRepository<Customer> customerRepo,
        IRepository<Package> packageRepo,
        IRepository<Order> orderRepo,
        IRepository<Gym> gymRepo)
    {
        _subscriptionRepo = subscriptionRepo;
        _customerRepo = customerRepo;
        _packageRepo = packageRepo;
        _orderRepo = orderRepo;
        _gymRepo = gymRepo;
    }

    // GET: Index
    public async Task<IActionResult> Index()
    {
        var gym = await GetCurrentGymAsync();

        if (gym == null)
            return Forbid();

        var subscriptions = await _subscriptionRepo.GetListAsync(
            filter: s => s.Package.Section.GymId == gym.Id,
            includes: new Expression<Func<Subscription, object>>[]
            {
                s => s.Customer,
                s => s.Package,
                s => s.Order
            },
            isTracked: false
        );

        return View(subscriptions);
    }

    // GET: Details
    public async Task<IActionResult> Details(int id)
    {
        var gym = await GetCurrentGymAsync();

        if (gym == null)
            return Forbid();

        var subscription = await _subscriptionRepo.GetOneAsync(
            filter: s =>
                s.Id == id &&
                s.Package.Section.GymId == gym.Id,
            includes: new Expression<Func<Subscription, object>>[]
            {
                s => s.Customer,
                s => s.Package,
                s => s.Order
            },
            isTracked: false
        );

        if (subscription == null)
            return NotFound();

        return View(subscription);
    }

    // GET: Create
    public async Task<IActionResult> Create()
    {
        var gym = await GetCurrentGymAsync();

        if (gym == null)
            return Forbid();

        await LoadDropdownsAsync(gym.Id);

        return View();
    }

    // POST: Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Price,StartDate,EndDate,Status,CustomerId,PackageId,OrderId")]
        Subscription subscription)
    {
        var gym = await GetCurrentGymAsync();

        if (gym == null)
            return Forbid();

        // Navigation properties are loaded by EF, not submitted by the form.
        ModelState.Remove(nameof(Subscription.Customer));
        ModelState.Remove(nameof(Subscription.Package));
        ModelState.Remove(nameof(Subscription.Order));

        // Validate Customer belongs to this Gym.
        bool customerExists = await _customerRepo.AnyAsync(
            c => c.Id == subscription.CustomerId &&
                 c.Orders.Any(o => o.GymId == gym.Id)
        );

        if (!customerExists)
            ModelState.AddModelError(
                "CustomerId",
                "Selected customer does not belong to this gym."
            );

        // Validate Package belongs to this Gym and is active.
        bool packageExists = await _packageRepo.AnyAsync(
            p => p.Id == subscription.PackageId &&
                 p.Section.GymId == gym.Id &&
                 p.Status
        );

        if (!packageExists)
            ModelState.AddModelError(
                "PackageId",
                "Selected package is invalid."
            );

        // Validate optional Order.
        if (subscription.OrderId.HasValue)
        {
            bool orderExists = await _orderRepo.AnyAsync(
                o => o.Id == subscription.OrderId.Value &&
                     o.GymId == gym.Id &&
                     o.CustomerId == subscription.CustomerId
            );

            if (!orderExists)
                ModelState.AddModelError(
                    "OrderId",
                    "Selected order is invalid."
                );
        }

        // Validate subscription dates.
        if (subscription.EndDate <= subscription.StartDate)
        {
            ModelState.AddModelError(
                "EndDate",
                "End date must be after start date."
            );
        }

        if (!ModelState.IsValid)
        {
            await LoadDropdownsAsync(
                gym.Id,
                subscription.CustomerId,
                subscription.PackageId
            );

            return View(subscription);
        }

        await _subscriptionRepo.AddAsync(subscription);
        await _subscriptionRepo.CommitAsync();

        TempData["Successful"] = "Subscription created successfully.";

        return RedirectToAction(nameof(Index));
    }

    // GET: Edit
    public async Task<IActionResult> Edit(int id)
    {
        var gym = await GetCurrentGymAsync();

        if (gym == null)
            return Forbid();

        var subscription = await _subscriptionRepo.GetOneAsync(
            filter: s =>
                s.Id == id &&
                s.Package.Section.GymId == gym.Id
        );

        if (subscription == null)
            return NotFound();

        await LoadDropdownsAsync(
            gym.Id,
            subscription.CustomerId,
            subscription.PackageId,
            subscription.Id
        );

        return View(subscription);
    }

    // POST: Edit
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,Price,StartDate,EndDate,Status,CustomerId,PackageId,OrderId")]
        Subscription subscription)
    {
        if (id != subscription.Id)
            return BadRequest();

        var gym = await GetCurrentGymAsync();

        if (gym == null)
            return Forbid();

        var existingSubscription = await _subscriptionRepo.GetOneAsync(
            filter: s =>
                s.Id == id &&
                s.Package.Section.GymId == gym.Id
        );

        if (existingSubscription == null)
            return NotFound();

        ModelState.Remove(nameof(Subscription.Customer));
        ModelState.Remove(nameof(Subscription.Package));
        ModelState.Remove(nameof(Subscription.Order));

        bool customerExists = await _customerRepo.AnyAsync(
            c => c.Id == subscription.CustomerId &&
                 c.Orders.Any(o => o.GymId == gym.Id)
        );

        if (!customerExists)
            ModelState.AddModelError(
                "CustomerId",
                "Selected customer does not belong to this gym."
            );

        bool packageExists = await _packageRepo.AnyAsync(
            p => p.Id == subscription.PackageId &&
                 p.Section.GymId == gym.Id &&
                 p.Status
        );

        if (!packageExists)
            ModelState.AddModelError(
                "PackageId",
                "Selected package is invalid."
            );

        if (subscription.OrderId.HasValue)
        {
            bool orderExists = await _orderRepo.AnyAsync(
                o => o.Id == subscription.OrderId.Value &&
                     o.GymId == gym.Id &&
                     o.CustomerId == subscription.CustomerId
            );

            if (!orderExists)
                ModelState.AddModelError(
                    "OrderId",
                    "Selected order is invalid."
                );
        }

        if (subscription.EndDate <= subscription.StartDate)
        {
            ModelState.AddModelError(
                "EndDate",
                "End date must be after start date."
            );
        }

        if (!ModelState.IsValid)
        {
            await LoadDropdownsAsync(
                gym.Id,
                subscription.CustomerId,
                subscription.PackageId,
                subscription.Id
            );

            return View(subscription);
        }

        existingSubscription.Price = subscription.Price;
        existingSubscription.StartDate = subscription.StartDate;
        existingSubscription.EndDate = subscription.EndDate;
        existingSubscription.Status = subscription.Status;
        existingSubscription.CustomerId = subscription.CustomerId;
        existingSubscription.PackageId = subscription.PackageId;
        existingSubscription.OrderId = subscription.OrderId;

        _subscriptionRepo.Update(existingSubscription);

        await _subscriptionRepo.CommitAsync();

        TempData["Successful"] = "Subscription updated successfully.";

        return RedirectToAction(nameof(Index));
    }

    // GET: Delete
    public async Task<IActionResult> Delete(int id)
    {
        var gym = await GetCurrentGymAsync();

        if (gym == null)
            return Forbid();

        var subscription = await _subscriptionRepo.GetOneAsync(
            filter: s =>
                s.Id == id &&
                s.Package.Section.GymId == gym.Id,
            includes: new Expression<Func<Subscription, object>>[]
            {
                s => s.Customer,
                s => s.Package
            },
            isTracked: false
        );

        if (subscription == null)
            return NotFound();

        return View(subscription);
    }

    // POST: Delete
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var gym = await GetCurrentGymAsync();

        if (gym == null)
            return Forbid();

        var subscription = await _subscriptionRepo.GetOneAsync(
            filter: s =>
                s.Id == id &&
                s.Package.Section.GymId == gym.Id
        );

        if (subscription == null)
            return NotFound();

        _subscriptionRepo.Remove(subscription);

        try
        {
            await _subscriptionRepo.CommitAsync();
        }
        catch (DbUpdateException)
        {
            TempData["Error"] =
                "Cannot delete this subscription because it is related to other records.";

            return RedirectToAction(nameof(Index));
        }

        TempData["Successful"] = "Subscription deleted successfully.";

        return RedirectToAction(nameof(Index));
    }

    // Get current Gym
    private async Task<Gym?> GetCurrentGymAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId))
            return null;

        return await _gymRepo.GetOneAsync(
            filter: g => g.AdminUserId == userId,
            isTracked: false
        );
    }

    // Load dropdowns
    private async Task LoadDropdownsAsync(
        int gymId,
        int? selectedCustomerId = null,
        int? selectedPackageId = null,
        int? subscriptionId = null)
    {
        var customers = await _customerRepo.GetListAsync(
            filter: c =>
                c.Orders.Any(o => o.GymId == gymId) ||
                (subscriptionId.HasValue &&
                 c.Subscriptions.Any(s => s.Id == subscriptionId.Value)),
            isTracked: false
        );

        var packages = await _packageRepo.GetListAsync(
            filter: p =>
                p.Section.GymId == gymId &&
                (p.Status ||
                 (selectedPackageId.HasValue &&
                  p.Id == selectedPackageId.Value)),
            isTracked: false
        );

        var orders = await _orderRepo.GetListAsync(
            filter: o =>
                o.GymId == gymId &&
                (!selectedCustomerId.HasValue ||
                 o.CustomerId == selectedCustomerId.Value),
            isTracked: false
        );

        ViewBag.Customers = customers.Select(c => new SelectListItem
        {
            Value = c.Id.ToString(),
            Text = c.FName + " " + c.LName,
            Selected = c.Id == selectedCustomerId
        }).ToList();

        ViewBag.Packages = new SelectList(
            packages,
            "Id",
            "Title",
            selectedPackageId
        );

        ViewBag.Orders = orders.Select(o => new SelectListItem
        {
            Value = o.Id.ToString(),
            Text = $"Order #{o.Id} - {o.TotalPrice}",
            Selected = o.Id == null ? false : o.Id == ViewBag.SelectedOrderId
        }).ToList();
    }
}
