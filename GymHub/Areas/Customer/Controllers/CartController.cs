using CustomerEntity = GymHub.Models.Customer;
using GymHub.Utilities;
using GymHub.ViewModel.Customer;

namespace GymHub.Areas.Customer.Controllers
{
    [Area(CD.CUSTOMER_AREA)]
    [Authorize(Roles = CD.CUSTOMER)]
    public class CartController : CustomerControllerBase
    {
        private readonly IRepository<Package> _packageRepository;
        private readonly IRepository<Coach> _coachRepository;
        private readonly IRepository<Product> _productRepository;
        private readonly IRepository<CartProduct> _cartProductRepository;
        private readonly IRepository<CartCoach> _cartCoachRepository;
        private readonly StripePaymentService _stripeService;

        public CartController(
            UserManager<ApplicationUser> userManager,
            IRepository<CustomerEntity> customerRepository,
            IRepository<Cart> cartRepository,
            IRepository<Package> packageRepository,
            IRepository<Coach> coachRepository,
            IRepository<Product> productRepository,
            IRepository<CartProduct> cartProductRepository,
            IRepository<CartCoach> cartCoachRepository,
            StripePaymentService stripeService)
            : base(userManager, customerRepository, cartRepository)
        {
            _packageRepository = packageRepository;
            _coachRepository = coachRepository;
            _productRepository = productRepository;
            _cartProductRepository = cartProductRepository;
            _cartCoachRepository = cartCoachRepository;
            _stripeService = stripeService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var customer = await GetCurrentCustomerAsync();
            if (customer == null)
                return MissingCustomerProfile();

            var carts = await CartRepository.Query(isTracked: false)
                .Where(c => c.CustomerId == customer.Id && c.GymId != null)
                .Include(c => c.Gym)
                .Include(c => c.Package).ThenInclude(p => p!.Section).ThenInclude(s => s.Gym)
                .Include(c => c.CoachItems).ThenInclude(ci => ci.Coach).ThenInclude(co => co!.Section).ThenInclude(s => s.Gym)
                .Include(c => c.CartProducts).ThenInclude(cp => cp.Product).ThenInclude(p => p.Gym)
                .Include(c => c.CartProducts).ThenInclude(cp => cp.Product).ThenInclude(p => p.Sizes)
                .Include(c => c.CartProducts).ThenInclude(cp => cp.Product).ThenInclude(p => p.Colors)
                .AsSplitQuery()
                .AsNoTracking()
                .OrderBy(c => c.Gym!.Name)
                .ToListAsync();

            var vm = new CartVM
            {
                CardPaymentsAvailable = _stripeService.IsConfigured
            };

            foreach (var cart in carts)
            {
                var group = new CartGroupVM
                {
                    CartId = cart.Id,
                    GymId = cart.GymId ?? 0,
                    GymName = cart.Gym?.Name ?? "Gym",
                    Package = cart.Package == null ? null : new PackageCardVM
                    {
                        Id = cart.Package.Id,
                        Title = cart.Package.Title,
                        Price = cart.Package.Price,
                        Duration = cart.Package.Duration,
                        Invitation = cart.Package.Invitation,
                        Freeze = cart.Package.Freeze,
                        Massage = cart.Package.Massage,
                        Spa = cart.Package.Spa,
                        SectionName = cart.Package.Section?.Name ?? string.Empty,
                        GymName = cart.Package.Section?.Gym?.Name ?? cart.Gym?.Name ?? "Gym",
                        IsAvailable = cart.Package.Status && cart.Package.Section?.Gym != null
                    },
                    Coaches = cart.CoachItems
                        .Where(ci => ci.Coach != null)
                        .OrderBy(ci => ci.Id)
                        .Select(ci => new CoachCardVM
                        {
                            Id = ci.CoachId,
                            CartCoachId = ci.Id,
                            FullName = $"{ci.Coach.FName} {ci.Coach.LName}".Trim(),
                            Bio = ci.Coach.Bio,
                            Price = ci.Coach.Price,
                            MainImage = ci.Coach.MainImage,
                            SectionName = ci.Coach.Section?.Name ?? string.Empty,
                            GymName = ci.Coach.Section?.Gym?.Name ?? cart.Gym?.Name ?? "Gym",
                            IsAvailable = ci.Coach.Status && ci.Coach.Section?.Gym != null
                        })
                        .ToList(),
                    Products = cart.CartProducts
                        .Where(cp => cp.Product != null)
                        .OrderBy(cp => cp.Id)
                        .Select(cp => new CartProductVM
                        {
                            Id = cp.Id,
                            ProductId = cp.ProductId,
                            Name = cp.Product.Name,
                            MainImage = cp.Product.MainImage,
                            UnitPrice = cp.Product.Price,
                            Quantity = cp.Quantity,
                            Stock = cp.Product.Stock,
                            Size = cp.Size,
                            Color = cp.Color,
                            AvailableSizes = cp.Product.Sizes
                                .Where(s => s.Size.HasValue)
                                .Select(s => s.Size!.Value.ToString())
                                .Distinct()
                                .OrderBy(s => s)
                                .ToList(),
                            AvailableColors = cp.Product.Colors
                                .Where(c => c.Color.HasValue)
                                .Select(c => c.Color!.Value.ToString())
                                .Distinct()
                                .OrderBy(c => c)
                                .ToList(),
                            GymName = cp.Product.Gym?.Name ?? cart.Gym?.Name ?? "Gym",
                            IsAvailable = cp.Product.Status && cp.Product.Stock >= cp.Quantity
                        })
                        .ToList()
                };

                // Skip carts left empty (e.g. after a product was removed from another tab).
                if (group.Package == null && group.Coaches.Count == 0 && group.Products.Count == 0)
                    continue;

                vm.Carts.Add(group);
            }

            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> AddPackage(int packageId, string? returnUrl = null)
        {
            var customer = await GetCurrentCustomerAsync();
            if (customer == null)
                return MissingCustomerProfile();

            var package = await _packageRepository.Query(isTracked: false)
                .Include(p => p.Section).ThenInclude(s => s.Gym)
                .FirstOrDefaultAsync(p => p.Id == packageId && p.Status);

            if (package?.Section?.Gym == null)
            {
                TempData["Error"] = "This package is not available.";
                return RedirectToLocalOr(returnUrl, "Index", "Cart");
            }

            // The package goes into the cart dedicated to this gym only.
            var cart = await GetOrCreateCartAsync(customer.Id, package.Section.GymId);
            if (cart.PackageId == packageId)
            {
                TempData["Successful"] = "This package is already in this gym's cart.";
                return RedirectToLocalOr(returnUrl, "Index", "Cart");
            }

            cart.PackageId = package.Id;
            CartRepository.Update(cart);
            await CartRepository.CommitAsync();

            TempData["Successful"] = $"Package \"{package.Title}\" added to your {package.Section.Gym.Name} cart.";
            return RedirectToLocalOr(returnUrl, "Index", "Cart");
        }

        [HttpPost]
        public async Task<IActionResult> AddCoach(int coachId, string? returnUrl = null)
        {
            var customer = await GetCurrentCustomerAsync();
            if (customer == null)
                return MissingCustomerProfile();

            var coach = await _coachRepository.Query(isTracked: false)
                .Include(c => c.Section).ThenInclude(s => s.Gym)
                .FirstOrDefaultAsync(c => c.Id == coachId && c.Status);

            if (coach?.Section?.Gym == null)
            {
                TempData["Error"] = "This coach is not available.";
                return RedirectToLocalOr(returnUrl, "Index", "Cart");
            }

            // A coach is a removable cart line item inside the coach's gym cart,
            // and only becomes a coaching subscription after checkout.
            var cart = await GetOrCreateCartAsync(customer.Id, coach.Section.GymId);
            var alreadyInCart = await _cartCoachRepository.AnyAsync(
                cc => cc.CartId == cart.Id && cc.CoachId == coachId);
            if (alreadyInCart)
            {
                TempData["Successful"] = "This coach is already in this gym's cart.";
                return RedirectToLocalOr(returnUrl, "Index", "Cart");
            }

            await _cartCoachRepository.AddAsync(new CartCoach
            {
                CartId = cart.Id,
                CoachId = coachId
            });
            await _cartCoachRepository.CommitAsync();

            TempData["Successful"] = $"Coach \"{coach.FName} {coach.LName}\" added to your {coach.Section.Gym.Name} cart.";
            return RedirectToLocalOr(returnUrl, "Index", "Cart");
        }

        [HttpPost]
        public async Task<IActionResult> AddProduct(int productId, int quantity, string? size, string? color, string? returnUrl)
        {
            var customer = await GetCurrentCustomerAsync();
            if (customer == null)
                return MissingCustomerProfile();

            var product = await _productRepository.Query(isTracked: false)
                .Include(p => p.Sizes)
                .Include(p => p.Colors)
                .FirstOrDefaultAsync(p => p.Id == productId);

            if (product == null || !product.Status || product.GymId <= 0)
            {
                TempData["Error"] = "This product is not available.";
                return RedirectToLocalOr(returnUrl);
            }

            if (product.Stock <= 0)
            {
                TempData["Error"] = "This product is out of stock.";
                return RedirectToLocalOr(returnUrl);
            }

            if (quantity < 1)
                quantity = 1;

            var availableSizes = product.Sizes
                .Where(s => s.Size.HasValue)
                .Select(s => s.Size!.Value.ToString())
                .Distinct()
                .ToList();
            var availableColors = product.Colors
                .Where(c => c.Color.HasValue)
                .Select(c => c.Color!.Value.ToString())
                .Distinct()
                .ToList();

            string? normalizedSize = null;
            string? normalizedColor = null;

            if (availableSizes.Count > 0)
            {
                normalizedSize = availableSizes.FirstOrDefault(s =>
                    string.Equals(s, size?.Trim(), StringComparison.OrdinalIgnoreCase));
                if (normalizedSize == null)
                {
                    TempData["Error"] = "Please select a valid size.";
                    return RedirectToLocalOr(returnUrl);
                }
            }

            if (availableColors.Count > 0)
            {
                normalizedColor = availableColors.FirstOrDefault(c =>
                    string.Equals(c, color?.Trim(), StringComparison.OrdinalIgnoreCase));
                if (normalizedColor == null)
                {
                    TempData["Error"] = "Please select a valid color.";
                    return RedirectToLocalOr(returnUrl);
                }
            }

            // Products always live in the separate cart of the gym that sells them.
            var cart = await GetOrCreateCartAsync(customer.Id, product.GymId);

            var existing = (await _cartProductRepository.GetListAsync(
                    cp => cp.CartId == cart.Id && cp.ProductId == productId))
                .FirstOrDefault(cp => cp.Size == normalizedSize && cp.Color == normalizedColor);

            var newQuantity = (existing?.Quantity ?? 0) + quantity;
            if (newQuantity > product.Stock)
            {
                TempData["Error"] = existing != null
                    ? $"You already have {existing.Quantity} in your cart; only {product.Stock} item(s) of \"{product.Name}\" are in stock."
                    : $"Only {product.Stock} item(s) of \"{product.Name}\" are in stock.";
                return RedirectToLocalOr(returnUrl);
            }

            if (existing != null)
            {
                existing.Quantity = newQuantity;
                _cartProductRepository.Update(existing);
            }
            else
            {
                await _cartProductRepository.AddAsync(new CartProduct
                {
                    CartId = cart.Id,
                    ProductId = productId,
                    Quantity = quantity,
                    Size = normalizedSize,
                    Color = normalizedColor
                });
            }

            await _cartProductRepository.CommitAsync();

            TempData["Successful"] = $"\"{product.Name}\" added to your cart.";
            return RedirectToLocalOr(returnUrl);
        }

        /// <summary>
        /// Changes the selected size/color of a product already in the cart.
        /// Only options that still exist on the product are accepted; if the same
        /// product/size/color combination already exists in this gym cart the two
        /// lines are merged instead of creating duplicates.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> UpdateOptions(int cartProductId, string? size, string? color)
        {
            var customer = await GetCurrentCustomerAsync();
            if (customer == null)
                return MissingCustomerProfile();

            var cartProduct = await _cartProductRepository.Query()
                .Include(cp => cp.Cart)
                .Include(cp => cp.Product).ThenInclude(p => p.Sizes)
                .Include(cp => cp.Product).ThenInclude(p => p.Colors)
                .FirstOrDefaultAsync(cp => cp.Id == cartProductId && cp.Cart.CustomerId == customer.Id);

            if (cartProduct == null)
            {
                TempData["Error"] = "Cart item not found.";
                return RedirectToAction(nameof(Index));
            }

            if (!cartProduct.Product.Status)
            {
                TempData["Error"] = "This product is no longer available.";
                return RedirectToAction(nameof(Index));
            }

            var availableSizes = cartProduct.Product.Sizes
                .Where(s => s.Size.HasValue)
                .Select(s => s.Size!.Value.ToString())
                .Distinct()
                .ToList();
            var availableColors = cartProduct.Product.Colors
                .Where(c => c.Color.HasValue)
                .Select(c => c.Color!.Value.ToString())
                .Distinct()
                .ToList();

            string? normalizedSize = null;
            string? normalizedColor = null;

            if (availableSizes.Count > 0)
            {
                normalizedSize = availableSizes.FirstOrDefault(s =>
                    string.Equals(s, size?.Trim(), StringComparison.OrdinalIgnoreCase));
                if (normalizedSize == null)
                {
                    TempData["Error"] = "Please select a valid size.";
                    return RedirectToAction(nameof(Index));
                }
            }

            if (availableColors.Count > 0)
            {
                normalizedColor = availableColors.FirstOrDefault(c =>
                    string.Equals(c, color?.Trim(), StringComparison.OrdinalIgnoreCase));
                if (normalizedColor == null)
                {
                    TempData["Error"] = "Please select a valid color.";
                    return RedirectToAction(nameof(Index));
                }
            }

            if (string.Equals(cartProduct.Size ?? string.Empty, normalizedSize ?? string.Empty, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(cartProduct.Color ?? string.Empty, normalizedColor ?? string.Empty, StringComparison.OrdinalIgnoreCase))
            {
                TempData["Successful"] = "Product options are already up to date.";
                return RedirectToAction(nameof(Index));
            }

            var siblings = await _cartProductRepository.GetListAsync(
                cp => cp.CartId == cartProduct.CartId && cp.ProductId == cartProduct.ProductId && cp.Id != cartProduct.Id);

            var duplicate = siblings.FirstOrDefault(cp =>
                string.Equals(cp.Size ?? string.Empty, normalizedSize ?? string.Empty, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(cp.Color ?? string.Empty, normalizedColor ?? string.Empty, StringComparison.OrdinalIgnoreCase));

            if (duplicate != null)
            {
                var mergedQuantity = duplicate.Quantity + cartProduct.Quantity;
                if (mergedQuantity > cartProduct.Product.Stock)
                {
                    TempData["Error"] = $"Only {cartProduct.Product.Stock} item(s) of \"{cartProduct.Product.Name}\" are in stock; reduce the quantity before switching to this option.";
                    return RedirectToAction(nameof(Index));
                }

                duplicate.Quantity = mergedQuantity;
                _cartProductRepository.Update(duplicate);
                _cartProductRepository.Remove(cartProduct);
                await _cartProductRepository.CommitAsync();

                TempData["Successful"] = $"Product options updated and matching items merged (quantity {mergedQuantity}).";
                return RedirectToAction(nameof(Index));
            }

            cartProduct.Size = normalizedSize;
            cartProduct.Color = normalizedColor;
            _cartProductRepository.Update(cartProduct);
            await _cartProductRepository.CommitAsync();

            TempData["Successful"] = "Product options updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> UpdateQuantity(int cartProductId, int quantity)
        {
            var wantsJson = IsAjaxRequest();
            var customer = await GetCurrentCustomerAsync();
            if (customer == null)
            {
                if (wantsJson)
                    return Json(new { success = false, message = "Your profile could not be found. Please sign in again." });
                return MissingCustomerProfile();
            }

            var cartProduct = await _cartProductRepository.Query()
                .Include(cp => cp.Cart)
                .Include(cp => cp.Product)
                .FirstOrDefaultAsync(cp => cp.Id == cartProductId && cp.Cart.CustomerId == customer.Id);

            if (cartProduct == null)
                return QuantityError("Cart item not found.");

            if (quantity < 1)
                return QuantityError("Quantity must be at least 1.");

            if (!cartProduct.Product.Status)
                return QuantityError("This product is no longer available.");

            if (quantity > cartProduct.Product.Stock)
                return QuantityError($"Only {cartProduct.Product.Stock} item(s) of \"{cartProduct.Product.Name}\" are in stock.");

            if (cartProduct.Quantity != quantity)
            {
                cartProduct.Quantity = quantity;
                _cartProductRepository.Update(cartProduct);
                await _cartProductRepository.CommitAsync();
            }

            if (!wantsJson)
            {
                TempData["Successful"] = "Cart updated.";
                return RedirectToAction(nameof(Index));
            }

            // Refresh both the affected gym cart totals and the combined order summary.
            var totals = await LoadCartTotalsAsync(customer.Id);
            var lineTotal = cartProduct.Product.Price * cartProduct.Quantity;
            var cartTotals = totals.Groups.GetValueOrDefault(cartProduct.CartId);

            return Json(new
            {
                success = true,
                cartProductId = cartProduct.Id,
                cartId = cartProduct.CartId,
                quantity = cartProduct.Quantity,
                stock = cartProduct.Product.Stock,
                lineTotal,
                cartTotal = cartTotals.Total,
                cartProductsTotal = cartTotals.ProductsTotal,
                cartItemsCount = cartTotals.ItemsCount,
                productsTotal = totals.ProductsTotal,
                itemsCount = totals.ItemsCount,
                grandTotal = totals.GrandTotal
            });

            IActionResult QuantityError(string message)
            {
                if (wantsJson)
                    return BadRequest(new { success = false, message });

                TempData["Error"] = message;
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        public async Task<IActionResult> RemoveProduct(int cartProductId)
        {
            var customer = await GetCurrentCustomerAsync();
            if (customer == null)
                return MissingCustomerProfile();

            var cartProduct = await _cartProductRepository.Query()
                .Include(cp => cp.Cart)
                .FirstOrDefaultAsync(cp => cp.Id == cartProductId && cp.Cart.CustomerId == customer.Id);

            if (cartProduct == null)
            {
                TempData["Error"] = "Cart item not found.";
                return RedirectToAction(nameof(Index));
            }

            var cartId = cartProduct.CartId;
            _cartProductRepository.Remove(cartProduct);
            await _cartProductRepository.CommitAsync();
            await DeleteCartIfEmptyAsync(cartId);

            TempData["Successful"] = "Product removed from your cart.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> RemovePackage(int cartId)
        {
            var customer = await GetCurrentCustomerAsync();
            if (customer == null)
                return MissingCustomerProfile();

            var cart = await CartRepository.GetOneAsync(c => c.Id == cartId && c.CustomerId == customer.Id);
            if (cart == null || cart.PackageId == null)
            {
                TempData["Error"] = "No package in your cart.";
                return RedirectToAction(nameof(Index));
            }

            cart.PackageId = null;
            CartRepository.Update(cart);
            await CartRepository.CommitAsync();
            await DeleteCartIfEmptyAsync(cart.Id);

            TempData["Successful"] = "Package removed from your cart.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> RemoveCoach(int cartCoachId)
        {
            var customer = await GetCurrentCustomerAsync();
            if (customer == null)
                return MissingCustomerProfile();

            var cartCoach = await _cartCoachRepository.Query()
                .Include(cc => cc.Cart)
                .FirstOrDefaultAsync(cc => cc.Id == cartCoachId && cc.Cart.CustomerId == customer.Id);

            if (cartCoach == null)
            {
                TempData["Error"] = "No coach in your cart.";
                return RedirectToAction(nameof(Index));
            }

            var cartId = cartCoach.CartId;
            _cartCoachRepository.Remove(cartCoach);
            await _cartCoachRepository.CommitAsync();
            await DeleteCartIfEmptyAsync(cartId);

            TempData["Successful"] = "Coach removed from your cart.";
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Removes everything from every gym cart for the current customer.</summary>
        [HttpPost]
        public async Task<IActionResult> ClearCart()
        {
            var customer = await GetCurrentCustomerAsync();
            if (customer == null)
                return MissingCustomerProfile();

            var carts = await CartRepository.GetListAsync(c => c.CustomerId == customer.Id);
            var cartList = carts.ToList();
            if (cartList.Count == 0)
            {
                TempData["Error"] = "Your cart is already empty.";
                return RedirectToAction(nameof(Index));
            }

            // CartProducts and CartCoaches are removed with their cart (cascade delete).
            CartRepository.RemoveRange(cartList);
            await CartRepository.CommitAsync();

            TempData["Successful"] = "All items were removed from your carts.";
            return RedirectToAction(nameof(Index));
        }

        private bool IsAjaxRequest() =>
            string.Equals(
                Request.Headers["X-Requested-With"].ToString(),
                "XMLHttpRequest",
                StringComparison.OrdinalIgnoreCase);

        private async Task<CartSummaryTotals> LoadCartTotalsAsync(int customerId)
        {
            var carts = await CartRepository.Query(c => c.CustomerId == customerId, isTracked: false)
                .Select(c => new
                {
                    c.Id,
                    PackagePrice = c.Package != null ? c.Package.Price : 0m,
                    CoachesTotal = c.CoachItems.Sum(ci => (decimal?)ci.Coach.Price) ?? 0m,
                    ProductLines = c.CartProducts.Select(cp => new
                    {
                        cp.Quantity,
                        cp.Product.Price
                    }).ToList()
                })
                .ToListAsync();

            var result = new CartSummaryTotals();
            foreach (var cart in carts)
            {
                var productsTotal = cart.ProductLines.Sum(p => p.Price * p.Quantity);
                var itemsCount = cart.ProductLines.Sum(p => p.Quantity);
                var total = cart.PackagePrice + cart.CoachesTotal + productsTotal;

                result.Groups[cart.Id] = new CartGroupTotals(productsTotal, itemsCount, total);
                result.ProductsTotal += productsTotal;
                result.ItemsCount += itemsCount;
                result.GrandTotal += total;
            }

            return result;
        }

        private sealed class CartSummaryTotals
        {
            public Dictionary<int, CartGroupTotals> Groups { get; } = new();
            public decimal ProductsTotal { get; set; }
            public int ItemsCount { get; set; }
            public decimal GrandTotal { get; set; }
        }

        private readonly record struct CartGroupTotals(decimal ProductsTotal, int ItemsCount, decimal Total);
    }
}
