using System.Globalization;
using System.Threading.RateLimiting;
using GymHub.Data;
using GymHub.Utilities.DbSeeding;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity.UI.Services;
using Stripe;

namespace GymHub
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Stripe Configuration
            var stripeSecretKey = builder.Configuration["Stripe:SecretKey"]
                ?? throw new InvalidOperationException("Stripe Secret Key is missing.");

            StripeConfiguration.ApiKey = stripeSecretKey;

            // Add services to the container.
            builder.Services.AddControllersWithViews(options =>
            {
                options.Filters.Add(
                    new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute());
            });

            // Limit multipart upload size (images are capped at 5 MB by ImageUploadHelper).
            builder.Services.Configure<FormOptions>(options =>
            {
                options.MultipartBodyLengthLimit = 6 * 1024 * 1024;
            });

            // In-memory cache for short-lived, one-time password reset tickets.
            builder.Services.AddMemoryCache();

            // Data
            var connectionString =
                builder.Configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Connection string 'DefaultConnection' not found.");

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(connectionString));

            // Utilities
            builder.Services.AddScoped<IDbInitializer, DbInitializer>();

            // Generic Repository
            builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));

            // Email Sender
            builder.Services.AddTransient<IEmailSender, EmailSender>();

            // Stripe hosted Checkout for Visa / card payments.
            builder.Services.AddScoped<StripePaymentService>();

            // OTP Cleanup Service
            builder.Services.AddHostedService<OtpCleanupService>();

            // Rate limiting for authentication endpoints (per client IP).
            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                static string ClientKey(HttpContext context) =>
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

                options.AddPolicy("auth", context =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: $"auth:{ClientKey(context)}",
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 10,
                            Window = TimeSpan.FromMinutes(1),
                            QueueLimit = 0,
                            AutoReplenishment = true
                        }));

                options.AddPolicy("auth-sensitive", context =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: $"auth-sensitive:{ClientKey(context)}",
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 5,
                            Window = TimeSpan.FromMinutes(1),
                            QueueLimit = 0,
                            AutoReplenishment = true
                        }));

                options.OnRejected = async (context, cancellationToken) =>
                {
                    context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    {
                        context.HttpContext.Response.Headers.RetryAfter =
                            Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                    }
                    context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
                    await context.HttpContext.Response.WriteAsync(
                        "Too many attempts. Please wait a minute and try again.",
                        cancellationToken);
                };
            });

            // Identity
            builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;

                options.User.RequireUniqueEmail = true;
                // Usernames never contain spaces. Gym admin usernames are generated from the gym
                // name without whitespace (e.g. "Hulk Gym" -> "HulkGym"); '@' stays allowed for
                // legacy email-shaped accounts (SuperAdmin, seeded customers).
                options.User.AllowedUserNameCharacters = GymUserNameHelper.AllowedUserNameCharacters;
                options.SignIn.RequireConfirmedEmail = true;

                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                options.Lockout.AllowedForNewUsers = true;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = "/Identity/Account/Login";
                options.LogoutPath = "/Identity/Account/Logout";
                options.AccessDeniedPath = "/Identity/Account/AccessDenied";
            });

            // Fail fast in production if the public URL or allowed hosts are not configured.
            if (!builder.Environment.IsDevelopment())
            {
                var publicBaseUrl = builder.Configuration["App:PublicBaseUrl"];
                if (string.IsNullOrWhiteSpace(publicBaseUrl) ||
                    !Uri.TryCreate(publicBaseUrl, UriKind.Absolute, out _))
                {
                    throw new InvalidOperationException(
                        "App:PublicBaseUrl must be configured with an absolute URL outside Development (e.g. https://gymhub.example.com).");
                }

                var allowedHosts = builder.Configuration["AllowedHosts"];
                if (string.IsNullOrWhiteSpace(allowedHosts) || allowedHosts.Contains('*'))
                {
                    throw new InvalidOperationException(
                        "AllowedHosts must list the real host names outside Development (wildcard '*' is not allowed).");
                }
            }

            var app = builder.Build();

            // Database Initializer
            using (var scope = app.Services.CreateScope())
            {
                var dbInitializer =
                    scope.ServiceProvider.GetRequiredService<IDbInitializer>();

                await dbInitializer.InitializeAsync();
            }

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            // Basic security headers.
            app.Use(async (context, next) =>
            {
                var headers = context.Response.Headers;
                headers["X-Content-Type-Options"] = "nosniff";
                headers["X-Frame-Options"] = "DENY";
                headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
                headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
                headers["Content-Security-Policy"] =
                    "default-src 'self'; img-src 'self' data: blob:; style-src 'self' 'unsafe-inline'; " +
                    // Stripe hosted Checkout redirects the payment form to checkout.stripe.com,
                    // so that origin must be explicitly allowed in form-action.
                    "script-src 'self' 'unsafe-inline'; font-src 'self' data:; connect-src 'self'; " +
                    "frame-ancestors 'none'; base-uri 'self'; form-action 'self' https://checkout.stripe.com; object-src 'none'";
                await next();
            });

            app.UseHttpsRedirection();

            app.UseStaticFiles();

            app.UseRouting();

            app.UseRateLimiter();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();

            // Areas Route
            app.MapControllerRoute(
                name: "areas",
                pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            // Default Route: guest-first home page (public gyms listing).
            // Registered areas (Identity, Customer, GymAdmin, SuperAdmin) still match their own routes first.
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}",
                defaults: new { area = CD.CUSTOMER_AREA, controller = "Home", action = "Index" })
                .WithStaticAssets();

            app.Run();
        }
    }
}
