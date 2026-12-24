using System.Globalization;
using CustomerEntity = GymHub.Models.Customer;
using GymHub.Data;
using GymHub.Utilities;
using GymHub.ViewModel.Customer;

namespace GymHub.Areas.Customer.Controllers
{
    [Area(CD.CUSTOMER_AREA)]
    [Authorize(Roles = CD.CUSTOMER)]
    public class OrdersController : CustomerControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IRepository<Order> _orderRepository;
        private readonly StripePaymentService _stripeService;
        private readonly ILogger<OrdersController> _logger;

        public OrdersController(
            UserManager<ApplicationUser> userManager,
            IRepository<CustomerEntity> customerRepository,
            IRepository<Cart> cartRepository,
            IRepository<Order> orderRepository,
            ApplicationDbContext context,
            StripePaymentService stripeService,
            ILogger<OrdersController> logger)
            : base(userManager, customerRepository, cartRepository)
        {
            _orderRepository = orderRepository;
            _context = context;
            _stripeService = stripeService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var customer = await GetCurrentCustomerAsync();
            if (customer == null)
                return MissingCustomerProfile();

            var orders = await _orderRepository.Query(o => o.CustomerId == customer.Id, isTracked: false)
                .Include(o => o.Gym)
                .Include(o => o.OrderProducts)
                .Include(o => o.Subscription)
                .Include(o => o.CoachSubscriptions)
                .AsSplitQuery()
                .AsNoTracking()
                .OrderByDescending(o => o.OrderDate)
                .ThenByDescending(o => o.Id)
                .ToListAsync();

            var vm = orders.Select(o => new OrderListVM
            {
                Id = o.Id,
                OrderDate = o.OrderDate,
                TotalPrice = o.TotalPrice,
                Status = o.Status,
                PaymentMethod = o.PaymentMethod,
                GymName = o.Gym?.Name ?? "Gym",
                ItemsCount = o.OrderProducts.Count
                    + (o.Subscription != null ? 1 : 0)
                    + o.CoachSubscriptions.Count
            }).ToList();

            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var customer = await GetCurrentCustomerAsync();
            if (customer == null)
                return MissingCustomerProfile();

            var order = await _orderRepository.Query(o => o.Id == id && o.CustomerId == customer.Id, isTracked: false)
                .Include(o => o.Gym)
                .Include(o => o.OrderProducts).ThenInclude(op => op.Product)
                .Include(o => o.Subscription).ThenInclude(s => s!.Package).ThenInclude(p => p.Section)
                .Include(o => o.CoachSubscriptions).ThenInclude(cs => cs.Coach).ThenInclude(c => c.Section)
                .AsSplitQuery()
                .AsNoTracking()
                .FirstOrDefaultAsync();

            if (order == null)
            {
                TempData["Error"] = "Order not found.";
                return RedirectToAction(nameof(Index));
            }

            var vm = new OrderDetailsVM
            {
                Id = order.Id,
                OrderDate = order.OrderDate,
                TotalPrice = order.TotalPrice,
                Status = order.Status,
                PaymentMethod = order.PaymentMethod,
                GymName = order.Gym?.Name ?? "Gym",
                GymEmail = order.Gym?.Email,
                Products = order.OrderProducts
                    .OrderBy(op => op.Id)
                    .Select(op => new OrderItemVM
                    {
                        ProductId = op.ProductId,
                        Name = op.Product?.Name ?? "Product",
                        MainImage = op.Product?.MainImage,
                        Size = op.Size,
                        Color = op.Color,
                        Quantity = op.Quantity,
                        UnitPrice = op.UnitPrice
                    })
                    .ToList()
            };

            if (order.Subscription != null)
            {
                vm.Subscription = new SubscriptionSummaryVM
                {
                    Id = order.Subscription.Id,
                    PackageTitle = order.Subscription.Package?.Title ?? "Package",
                    SectionName = order.Subscription.Package?.Section?.Name ?? string.Empty,
                    Price = order.Subscription.Price,
                    StartDate = order.Subscription.StartDate,
                    EndDate = order.Subscription.EndDate,
                    Status = order.Subscription.Status
                };
            }

            vm.CoachSubscriptions = order.CoachSubscriptions
                .OrderBy(cs => cs.Id)
                .Select(cs => new CoachSubscriptionSummaryVM
                {
                    Id = cs.Id,
                    CoachName = cs.Coach != null ? $"{cs.Coach.FName} {cs.Coach.LName}".Trim() : "Coach",
                    SectionName = cs.Coach?.Section?.Name ?? string.Empty,
                    Price = cs.Price,
                    StartDate = cs.StartDate,
                    EndDate = cs.EndDate,
                    Status = cs.Status
                })
                .ToList();

            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Checkout(string? paymentMethod)
        {
            var selectedPaymentMethod =
                Enum.TryParse<PaymentMethod>(paymentMethod, ignoreCase: true, out var parsedPaymentMethod) &&
                Enum.IsDefined(parsedPaymentMethod)
                    ? parsedPaymentMethod
                    : PaymentMethod.Cash;

            if (selectedPaymentMethod == PaymentMethod.PayPal)
                selectedPaymentMethod = PaymentMethod.Cash;

            var customer = await GetCurrentCustomerAsync();
            if (customer == null)
                return MissingCustomerProfile();

            // Gather every gym's separate cart for this customer.
            var carts = await _context.Carts
                .Include(c => c.Package).ThenInclude(p => p!.Section).ThenInclude(s => s.Gym)
                .Include(c => c.CoachItems).ThenInclude(ci => ci.Coach).ThenInclude(co => co!.Section).ThenInclude(s => s.Gym)
                .Include(c => c.CartProducts).ThenInclude(cp => cp.Product).ThenInclude(p => p.Gym)
                .AsSplitQuery()
                .Where(c => c.CustomerId == customer.Id)
                .ToListAsync();

            if (carts.Count == 0)
            {
                TempData["Error"] = "Your cart is empty.";
                return RedirectToAction("Index", "Cart", new { area = CD.CUSTOMER_AREA });
            }

            // One package per gym (taken from that gym's own cart).
            var packages = new List<Package>();
            foreach (var cart in carts)
            {
                if (cart.Package is { Status: true } pkg && pkg.Section?.Gym != null &&
                    packages.All(p => p.Section.GymId != pkg.Section.GymId))
                {
                    packages.Add(pkg);
                }
            }

            // Every coach in any gym cart is a separate coaching line item.
            var coaches = carts
                .SelectMany(c => c.CoachItems)
                .Select(ci => ci.Coach)
                .Where(co => co is { Status: true } && co.Section?.Gym != null)
                .GroupBy(co => co.Id)
                .Select(g => g.First())
                .ToList();

            var productItems = carts
                .SelectMany(c => c.CartProducts)
                .Where(cp => cp.Product != null && cp.Product.Status)
                .ToList();

            if (packages.Count == 0 && coaches.Count == 0 && productItems.Count == 0)
            {
                TempData["Error"] = "Your cart has no available items to order.";
                return RedirectToAction("Index", "Cart", new { area = CD.CUSTOMER_AREA });
            }

            // Stock check per product (all size/colour variants combined).
            foreach (var group in productItems.GroupBy(cp => cp.ProductId))
            {
                var product = group.First().Product;
                var totalQuantity = group.Sum(cp => cp.Quantity);
                if (totalQuantity > product.Stock)
                {
                    TempData["Error"] = product.Stock <= 0
                        ? $"\"{product.Name}\" is out of stock. Please remove it from your cart."
                        : $"Only {product.Stock} item(s) of \"{product.Name}\" are in stock. Please update your cart.";
                    return RedirectToAction("Index", "Cart", new { area = CD.CUSTOMER_AREA });
                }
            }

            // One order per gym: all items of a gym (from that gym's cart) are grouped together.
            var groups = new Dictionary<int, CheckoutGroup>();
            CheckoutGroup GetGroup(int gymId)
            {
                if (!groups.TryGetValue(gymId, out var group))
                {
                    group = new CheckoutGroup(gymId);
                    groups[gymId] = group;
                }
                return group;
            }

            foreach (var package in packages)
                GetGroup(package.Section.GymId).Package = package;
            foreach (var coach in coaches)
                GetGroup(coach.Section.GymId).Coaches.Add(coach);
            foreach (var item in productItems)
                GetGroup(item.Product.GymId).Products.Add(item);

            if (selectedPaymentMethod == PaymentMethod.CreditCard)
                return await StartCardCheckoutAsync(customer, groups);

            var now = DateTime.UtcNow;
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var orders = new List<Order>();
                foreach (var group in groups.Values)
                {
                    var order = new Order
                    {
                        CustomerId = customer.Id,
                        GymId = group.GymId,
                        PaymentMethod = PaymentMethod.Cash,
                        Status = false, // Pending until the gym confirms it.
                        OrderDate = DateTime.Now,
                        TotalPrice = group.Total
                    };
                    _context.Orders.Add(order);
                    orders.Add(order);
                }

                // First save generates the order ids needed by subscriptions / order products.
                await _context.SaveChangesAsync();

                foreach (var group in groups.Values)
                {
                    var order = orders.First(o => o.GymId == group.GymId);

                    if (group.Package != null)
                    {
                        var durationDays = group.Package.Duration > 0 ? group.Package.Duration : 30;
                        _context.Subscriptions.Add(new Subscription
                        {
                            CustomerId = customer.Id,
                            PackageId = group.Package.Id,
                            OrderId = order.Id,
                            Price = group.Package.Price,
                            StartDate = now,
                            EndDate = now.AddDays(durationDays),
                            Status = true
                        });
                    }

                    foreach (var coach in group.Coaches)
                    {
                        _context.CoachSubscriptions.Add(new CoachSubscription
                        {
                            CustomerId = customer.Id,
                            CoachId = coach.Id,
                            OrderId = order.Id,
                            Price = coach.Price,
                            StartDate = now,
                            EndDate = now.AddDays(30),
                            Status = true
                        });
                    }

                    foreach (var cartProduct in group.Products)
                    {
                        _context.OrderProducts.Add(new OrderProduct
                        {
                            OrderId = order.Id,
                            ProductId = cartProduct.ProductId,
                            Quantity = cartProduct.Quantity,
                            UnitPrice = cartProduct.Product.Price,
                            Size = cartProduct.Size,
                            Color = cartProduct.Color
                        });

                        cartProduct.Product.Stock -= cartProduct.Quantity;
                    }
                }

                // Clear every gym cart for this customer.
                ClearCarts(carts);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                var firstOrder = orders.OrderBy(o => o.Id).First();
                TempData["Successful"] = groups.Count > 1
                    ? $"Orders placed successfully for {groups.Count} gyms! You can pay in cash at each gym on your first visit."
                    : "Order placed successfully! You can pay in cash at the gym on your first visit.";
                return RedirectToAction(nameof(Details), new { id = firstOrder.Id });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Checkout failed for customer {CustomerId}.", customer.Id);
                TempData["Error"] = "We couldn't complete your order right now. Please try again.";
                return RedirectToAction("Index", "Cart", new { area = CD.CUSTOMER_AREA });
            }
        }

        /// <summary>
        /// Creates pending order rows (snapshot of every gym cart) and redirects the customer to
        /// Stripe's hosted Checkout page for Visa / card payment. Stock and the carts are only
        /// updated after Stripe confirms the payment in <see cref="StripeSuccess"/>.
        /// </summary>
        private async Task<IActionResult> StartCardCheckoutAsync(
            CustomerEntity customer,
            Dictionary<int, CheckoutGroup> groups)
        {
            if (!_stripeService.IsConfigured)
            {
                TempData["Error"] = "Visa card payments via Stripe are not configured yet. Add Stripe:SecretKey or choose Cash.";
                return RedirectToAction("Index", "Cart", new { area = CD.CUSTOMER_AREA });
            }

            var now = DateTime.UtcNow;
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var orders = new List<Order>();
                foreach (var group in groups.Values)
                {
                    var order = new Order
                    {
                        CustomerId = customer.Id,
                        GymId = group.GymId,
                        PaymentMethod = PaymentMethod.CreditCard,
                        Status = false, // Pending until Stripe confirms the card payment.
                        OrderDate = DateTime.Now,
                        TotalPrice = group.Total
                    };
                    _context.Orders.Add(order);
                    orders.Add(order);
                }

                await _context.SaveChangesAsync();

                foreach (var group in groups.Values)
                {
                    var order = orders.First(o => o.GymId == group.GymId);

                    if (group.Package != null)
                    {
                        var durationDays = group.Package.Duration > 0 ? group.Package.Duration : 30;
                        _context.Subscriptions.Add(new Subscription
                        {
                            CustomerId = customer.Id,
                            PackageId = group.Package.Id,
                            OrderId = order.Id,
                            Price = group.Package.Price,
                            StartDate = now,
                            EndDate = now.AddDays(durationDays),
                            Status = false // Activated once Stripe confirms payment.
                        });
                    }

                    foreach (var coach in group.Coaches)
                    {
                        _context.CoachSubscriptions.Add(new CoachSubscription
                        {
                            CustomerId = customer.Id,
                            CoachId = coach.Id,
                            OrderId = order.Id,
                            Price = coach.Price,
                            StartDate = now,
                            EndDate = now.AddDays(30),
                            Status = false // Activated once Stripe confirms payment.
                        });
                    }

                    foreach (var cartProduct in group.Products)
                    {
                        _context.OrderProducts.Add(new OrderProduct
                        {
                            OrderId = order.Id,
                            ProductId = cartProduct.ProductId,
                            Quantity = cartProduct.Quantity,
                            UnitPrice = cartProduct.Product.Price,
                            Size = cartProduct.Size,
                            Color = cartProduct.Color
                        });
                    }
                }

                await _context.SaveChangesAsync();

                var orderIds = orders.Select(o => o.Id).ToList();
                var total = orders.Sum(o => o.TotalPrice);
                if (total <= 0m)
                {
                    await transaction.RollbackAsync();
                    TempData["Error"] = "Your cart total must be greater than zero for card payment.";
                    return RedirectToAction("Index", "Cart", new { area = CD.CUSTOMER_AREA });
                }

                var successBase = Url.Action(
                    nameof(StripeSuccess), "Orders", new { area = CD.CUSTOMER_AREA }, Request.Scheme)
                    ?? throw new InvalidOperationException("Unable to build the Stripe success URL.");
                var cancelBase = Url.Action(
                    nameof(StripeCancel), "Orders", new { area = CD.CUSTOMER_AREA }, Request.Scheme)
                    ?? throw new InvalidOperationException("Unable to build the Stripe cancel URL.");

                // Keep {CHECKOUT_SESSION_ID} unescaped so Stripe replaces it on redirect.
                var successUrl = $"{successBase}?session_id={{CHECKOUT_SESSION_ID}}";
                var cancelUrl = $"{cancelBase}?orders={string.Join(",", orderIds)}";

                var session = await _stripeService.CreateCardCheckoutSessionAsync(
                    total, customer.Id, customer.Email, orderIds, successUrl, cancelUrl);

                if (string.IsNullOrWhiteSpace(session.Url))
                    throw new InvalidOperationException("Stripe did not return a Checkout URL.");

                await transaction.CommitAsync();
                return Redirect(session.Url);
            }
            catch (Stripe.StripeException ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Stripe Checkout session creation failed for customer {CustomerId}.", customer.Id);
                TempData["Error"] = "We couldn't start the card payment with Stripe. Please try again or choose Cash.";
                return RedirectToAction("Index", "Cart", new { area = CD.CUSTOMER_AREA });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Card checkout failed for customer {CustomerId}.", customer.Id);
                TempData["Error"] = "We couldn't start the card payment right now. Please try again.";
                return RedirectToAction("Index", "Cart", new { area = CD.CUSTOMER_AREA });
            }
        }

        [HttpGet]
        public async Task<IActionResult> StripeSuccess(string? session_id)
        {
            var customer = await GetCurrentCustomerAsync();
            if (customer == null)
                return MissingCustomerProfile();

            if (string.IsNullOrWhiteSpace(session_id) || !_stripeService.IsConfigured)
            {
                TempData["Error"] = "Card payment could not be verified because the payment reference is missing.";
                return RedirectToAction("Index", "Cart", new { area = CD.CUSTOMER_AREA });
            }

            Stripe.Checkout.Session? session;
            try
            {
                session = await _stripeService.GetCardCheckoutSessionAsync(session_id.Trim());
            }
            catch (Stripe.StripeException ex)
            {
                _logger.LogError(ex, "Failed to retrieve Stripe Checkout session for customer {CustomerId}.", customer.Id);
                TempData["Error"] = "We couldn't verify your card payment with Stripe. If you were charged, please contact the gym.";
                return RedirectToAction(nameof(Index));
            }

            if (session == null)
            {
                TempData["Error"] = "Card payment session not found.";
                return RedirectToAction(nameof(Index));
            }

            var metadataCustomerId = GetMetadataValue(session.Metadata, "CustomerId");
            var orderIdsValue = GetMetadataValue(session.Metadata, "OrderIds");
            if (!int.TryParse(metadataCustomerId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var orderCustomerId) ||
                orderCustomerId != customer.Id ||
                string.IsNullOrWhiteSpace(orderIdsValue))
            {
                _logger.LogWarning("Stripe session metadata did not match customer {CustomerId}.", customer.Id);
                TempData["Error"] = "Card payment details could not be matched to your account.";
                return RedirectToAction(nameof(Index));
            }

            var orderIds = ParseOrderIds(orderIdsValue);
            if (orderIds.Count == 0)
            {
                TempData["Error"] = "Card payment order details are missing.";
                return RedirectToAction(nameof(Index));
            }

            var orders = await _context.Orders
                .Include(o => o.OrderProducts).ThenInclude(op => op.Product)
                .Include(o => o.Subscription).ThenInclude(s => s!.Package)
                .Include(o => o.CoachSubscriptions)
                .AsSplitQuery()
                .Where(o => orderIds.Contains(o.Id) &&
                            o.CustomerId == customer.Id &&
                            o.PaymentMethod == PaymentMethod.CreditCard)
                .ToListAsync();

            if (orders.Count != orderIds.Count)
            {
                TempData["Error"] = "Order not found.";
                return RedirectToAction(nameof(Index));
            }

            var firstOrderId = orders.OrderBy(o => o.Id).First().Id;

            // Idempotent: refreshing the success page must not decrement stock a second time.
            if (orders.All(o => o.Status))
            {
                TempData["Successful"] = "Your card payment was already confirmed. Enjoy your workout!";
                return RedirectToAction(nameof(Details), new { id = firstOrderId });
            }

            if (!string.Equals(session.PaymentStatus, "paid", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "Your card payment has not been completed yet. Please finish the Stripe Checkout page.";
                return RedirectToAction(nameof(Details), new { id = firstOrderId });
            }

            var expectedMinor = _stripeService.ToMinorUnit(orders.Sum(o => o.TotalPrice));
            if (session.AmountTotal.HasValue && session.AmountTotal.Value != expectedMinor)
            {
                _logger.LogWarning(
                    "Stripe session amount {StripeAmount} did not match expected amount {ExpectedAmount} for customer {CustomerId}.",
                    session.AmountTotal, expectedMinor, customer.Id);
                TempData["Error"] = "Card payment amount could not be verified. Please contact the gym.";
                return RedirectToAction(nameof(Index));
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var now = DateTime.UtcNow;
                foreach (var order in orders.Where(o => !o.Status))
                {
                    order.Status = true; // Paid via Stripe / Visa.

                    if (order.Subscription != null)
                    {
                        var durationDays = order.Subscription.Package != null && order.Subscription.Package.Duration > 0
                            ? order.Subscription.Package.Duration
                            : 30;
                        order.Subscription.Status = true;
                        order.Subscription.StartDate = now;
                        order.Subscription.EndDate = now.AddDays(durationDays);
                    }

                    foreach (var coachSubscription in order.CoachSubscriptions)
                    {
                        coachSubscription.Status = true;
                        coachSubscription.StartDate = now;
                        coachSubscription.EndDate = now.AddDays(30);
                    }

                    foreach (var orderProduct in order.OrderProducts)
                    {
                        if (orderProduct.Product == null)
                            continue;

                        orderProduct.Product.Stock -= orderProduct.Quantity;
                        if (orderProduct.Product.Stock < 0)
                        {
                            _logger.LogWarning(
                                "Product {ProductId} stock became negative ({Stock}) while confirming paid order {OrderId}.",
                                orderProduct.ProductId, orderProduct.Product.Stock, order.Id);
                        }
                    }
                }

                // Clear all gym carts now that the card payment has been captured.
                var carts = await _context.Carts
                    .Include(c => c.CartProducts)
                    .Include(c => c.CoachItems)
                    .Where(c => c.CustomerId == customer.Id)
                    .ToListAsync();
                ClearCarts(carts);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["Successful"] = "Payment successful via Visa! Your orders are confirmed and your subscriptions are active.";
                return RedirectToAction(nameof(Details), new { id = firstOrderId });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Failed to confirm paid Stripe checkout for customer {CustomerId}.", customer.Id);
                TempData["Error"] = "Your payment was received but we couldn't finalize the order. Please contact the gym with your payment reference.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        public async Task<IActionResult> StripeCancel(string? orders)
        {
            var customer = await GetCurrentCustomerAsync();
            if (customer == null)
                return MissingCustomerProfile();

            // Remove the unpaid pending snapshot created for the cancelled Checkout session.
            var orderIds = ParseOrderIds(orders);
            if (orderIds.Count > 0)
            {
                try
                {
                    var pendingOrders = await _context.Orders
                        .Include(o => o.OrderProducts)
                        .Include(o => o.Subscription)
                        .Include(o => o.CoachSubscriptions)
                        .Where(o => orderIds.Contains(o.Id) &&
                                    o.CustomerId == customer.Id &&
                                    o.PaymentMethod == PaymentMethod.CreditCard &&
                                    !o.Status)
                        .ToListAsync();

                    if (pendingOrders.Count > 0)
                    {
                        foreach (var order in pendingOrders)
                        {
                            if (order.OrderProducts.Count > 0)
                                _context.OrderProducts.RemoveRange(order.OrderProducts);
                            if (order.Subscription != null)
                                _context.Subscriptions.Remove(order.Subscription);
                            if (order.CoachSubscriptions.Count > 0)
                                _context.CoachSubscriptions.RemoveRange(order.CoachSubscriptions);
                            _context.Orders.Remove(order);
                        }

                        await _context.SaveChangesAsync();
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to clean up cancelled Stripe orders for customer {CustomerId}.", customer.Id);
                }
            }

            TempData["Error"] = "Card payment was cancelled. No payment was taken and your carts are unchanged.";
            return RedirectToAction("Index", "Cart", new { area = CD.CUSTOMER_AREA });
        }

        /// <summary>Removes every cart line item and the cart rows themselves for the given carts.</summary>
        private void ClearCarts(IEnumerable<Cart> carts)
        {
            var cartList = carts.ToList();
            if (cartList.Count == 0)
                return;

            var cartProducts = cartList.SelectMany(c => c.CartProducts).ToList();
            var cartCoaches = cartList.SelectMany(c => c.CoachItems).ToList();

            if (cartProducts.Count > 0)
                _context.CartProducts.RemoveRange(cartProducts);
            if (cartCoaches.Count > 0)
                _context.CartCoaches.RemoveRange(cartCoaches);
            _context.Carts.RemoveRange(cartList);
        }

        private static string? GetMetadataValue(IDictionary<string, string>? metadata, string key)
        {
            if (metadata == null)
                return null;

            foreach (var pair in metadata)
            {
                if (string.Equals(pair.Key, key, StringComparison.OrdinalIgnoreCase))
                    return pair.Value;
            }

            return null;
        }

        private static List<int> ParseOrderIds(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return new List<int>();

            return value
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(part => int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) ? id : 0)
                .Where(id => id > 0)
                .Distinct()
                .ToList();
        }

        private sealed class CheckoutGroup
        {
            public CheckoutGroup(int gymId)
            {
                GymId = gymId;
            }

            public int GymId { get; }
            public Package? Package { get; set; }
            public List<Coach> Coaches { get; } = new();
            public List<CartProduct> Products { get; } = new();

            public decimal Total =>
                (Package?.Price ?? 0m)
                + Coaches.Sum(c => c.Price)
                + Products.Sum(cp => cp.Product.Price * cp.Quantity);
        }
    }
}
