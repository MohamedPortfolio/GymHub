namespace GymHub.ViewModel.Customer
{
    /// <summary>
    /// Shopping cart page: one independent cart section per gym, plus the
    /// combined order summary used when placing the order for every gym at once.
    /// </summary>
    public class CartVM
    {
        public List<CartGroupVM> Carts { get; set; } = new();
        public bool CardPaymentsAvailable { get; set; }

        public decimal Total => Carts.Sum(c => c.Total);
        public int ProductsQuantity => Carts.Sum(c => c.Products.Sum(p => p.Quantity));
        public int GymCount => Carts.Count;
        public bool IsEmpty => Carts.Count == 0;
        public bool HasUnavailableItems => Carts.Any(c => c.HasUnavailableItems);
    }

    /// <summary>A single gym's cart (package + coaches + products for that gym).</summary>
    public class CartGroupVM
    {
        public int CartId { get; set; }
        public int GymId { get; set; }
        public string GymName { get; set; } = string.Empty;
        public PackageCardVM? Package { get; set; }
        public List<CoachCardVM> Coaches { get; set; } = new();
        public List<CartProductVM> Products { get; set; } = new();

        public decimal Total =>
            (Package?.Price ?? 0m) + Coaches.Sum(c => c.Price) + Products.Sum(p => p.LineTotal);

        public int PackagesCount => Package == null ? 0 : 1;
        public bool HasUnavailableItems =>
            Products.Any(p => !p.IsAvailable) ||
            (Package != null && !Package.IsAvailable) ||
            Coaches.Any(c => !c.IsAvailable);
    }

    public class CartProductVM
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? MainImage { get; set; }
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
        public int Stock { get; set; }
        public string? Size { get; set; }
        public string? Color { get; set; }
        /// <summary>Sizes currently offered by the product (empty when the product has no size options).</summary>
        public List<string> AvailableSizes { get; set; } = new();
        /// <summary>Colors currently offered by the product (empty when the product has no color options).</summary>
        public List<string> AvailableColors { get; set; } = new();
        public string GymName { get; set; } = string.Empty;
        public bool IsAvailable { get; set; }

        public bool HasSizeOptions => AvailableSizes.Count > 0;
        public bool HasColorOptions => AvailableColors.Count > 0;
        public bool CanChangeOptions => HasSizeOptions || HasColorOptions;

        public decimal LineTotal => UnitPrice * Quantity;
    }
}
