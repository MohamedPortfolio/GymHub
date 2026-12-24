using System.Globalization;
using Stripe;
using Stripe.Checkout;

namespace GymHub.Utilities
{
    /// <summary>
    /// Thin wrapper around Stripe Checkout (hosted page) used for Visa / card payments.
    /// Card data never touches this application; members are redirected to Stripe's secure page.
    /// </summary>
    public class StripePaymentService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<StripePaymentService> _logger;
        private readonly IStripeClient? _client;

        public StripePaymentService(IConfiguration configuration, ILogger<StripePaymentService> logger)
        {
            _configuration = configuration;
            _logger = logger;

            var secretKey = configuration["Stripe:SecretKey"];
            if (!string.IsNullOrWhiteSpace(secretKey))
            {
                _client = new StripeClient(secretKey.Trim());
            }
        }

        public bool IsConfigured => _client != null;

        public string Currency
        {
            get
            {
                var configured = _configuration["Stripe:Currency"];
                return string.IsNullOrWhiteSpace(configured) ? "egp" : configured.Trim().ToLowerInvariant();
            }
        }

        public long ToMinorUnit(decimal amount) =>
            checked((long)Math.Round(amount * 100m, MidpointRounding.AwayFromZero));

        public async Task<Session> CreateCardCheckoutSessionAsync(
            decimal amount,
            int customerId,
            string? customerEmail,
            IReadOnlyCollection<int> orderIds,
            string successUrl,
            string cancelUrl,
            CancellationToken cancellationToken = default)
        {
            if (_client == null)
                throw new InvalidOperationException("Stripe is not configured.");

            var currency = Currency;
            var options = new SessionCreateOptions
            {
                Mode = "payment",
                // Restrict the hosted Checkout page to Visa / Mastercard / card payments.
                AllowedPaymentMethodTypes = new List<string> { "card" },
                CustomerEmail = string.IsNullOrWhiteSpace(customerEmail) ? null : customerEmail.Trim(),
                ClientReferenceId = customerId.ToString(CultureInfo.InvariantCulture),
                SuccessUrl = successUrl,
                CancelUrl = cancelUrl,
                LineItems = new List<SessionLineItemOptions>
                {
                    new()
                    {
                        Quantity = 1,
                        PriceData = new SessionLineItemPriceDataOptions
                        {
                            Currency = currency,
                            UnitAmount = ToMinorUnit(amount),
                            ProductData = new SessionLineItemPriceDataProductDataOptions
                            {
                                Name = "GymHub order"
                            }
                        }
                    }
                },
                Metadata = new Dictionary<string, string>
                {
                    ["CustomerId"] = customerId.ToString(CultureInfo.InvariantCulture),
                    ["OrderIds"] = string.Join(",", orderIds)
                }
            };

            var service = new SessionService(_client);
            _logger.LogInformation(
                "Creating Stripe Checkout session for customer {CustomerId} with {OrderCount} order(s), amount {Amount} {Currency}.",
                customerId, orderIds.Count, amount, currency);

            return await service.CreateAsync(options, cancellationToken: cancellationToken);
        }

        public async Task<Session?> GetCardCheckoutSessionAsync(
            string sessionId,
            CancellationToken cancellationToken = default)
        {
            if (_client == null)
                return null;

            var service = new SessionService(_client);
            return await service.GetAsync(sessionId, cancellationToken: cancellationToken);
        }
    }
}
