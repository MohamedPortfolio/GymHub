using GymHub.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GymHub.Utilities.DbSeeding
{
    public class DbInitializer : IDbInitializer
    {
        private readonly ApplicationDbContext _context;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IConfiguration _configuration;
        private readonly IHostEnvironment _environment;
        private readonly ILogger<DbInitializer> _logger;

        public DbInitializer(
            ApplicationDbContext context,
            RoleManager<IdentityRole> roleManager,
            UserManager<ApplicationUser> userManager,
            IConfiguration configuration,
            IHostEnvironment environment,
            ILogger<DbInitializer> logger)
        {
            _context = context;
            _roleManager = roleManager;
            _userManager = userManager;
            _configuration = configuration;
            _environment = environment;
            _logger = logger;
        }

        public async Task InitializeAsync()
        {
            // Apply pending migrations (fail fast if the database is unavailable).
            if (_context.Database.GetPendingMigrations().Any())
            {
                await _context.Database.MigrateAsync();
            }

            // Seed roles idempotently.
            foreach (var roleName in new[] { CD.SUPER_ADMIN, CD.GYM_ADMIN, CD.EMPLOYEE, CD.CUSTOMER })
            {
                if (!await _roleManager.RoleExistsAsync(roleName))
                {
                    var roleResult = await _roleManager.CreateAsync(new IdentityRole(roleName));
                    if (!roleResult.Succeeded)
                    {
                        _logger.LogError(
                            "Failed to create role {Role}: {Errors}",
                            roleName,
                            string.Join("; ", roleResult.Errors.Select(e => e.Description)));
                    }
                }
            }

            // Seed realistic Egyptian gyms and their related data idempotently (only missing gyms are added).
            try
            {
                await EgyptianGymsSeeder.SeedAsync(_context, _logger);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Egyptian gyms seeding failed. The application will continue starting.");
            }

            // Seeded gyms and demo members are also real Identity accounts so they appear
            // in SuperAdmin -> Users, in role filters and can manage their own gym/profile.
            try
            {
                await EnsureSeededAccountsAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Seeding Identity accounts for demo gyms/customers failed. The application will continue starting.");
            }

            // The initial SuperAdmin account is seeded ONLY when credentials are explicitly configured
            // (user secrets / environment variables). No hardcoded credentials live in the source code.
            // Prefer setting in Development only:
            //   SeedAdmin:Email / SeedAdmin:Password (or env vars SeedAdmin__Email / SeedAdmin__Password).
            var seedEmail = _configuration["SeedAdmin:Email"];
            var seedPassword = _configuration["SeedAdmin:Password"];

            if (string.IsNullOrWhiteSpace(seedEmail) || string.IsNullOrWhiteSpace(seedPassword))
            {
                _logger.LogInformation("SuperAdmin seeding skipped because SeedAdmin:Email / SeedAdmin:Password are not configured.");
                return;
            }

            if (!_environment.IsDevelopment())
            {
                _logger.LogWarning("SuperAdmin seeding is enabled outside Development. Disable SeedAdmin settings after the first run.");
            }

            var user = await _userManager.FindByEmailAsync(seedEmail);
            if (user is null)
            {
                user = new ApplicationUser
                {
                    UserName = seedEmail,
                    Email = seedEmail,
                    FullName = "GymHub SuperAdmin",
                    EmailConfirmed = true
                };

                var createResult = await _userManager.CreateAsync(user, seedPassword);
                if (!createResult.Succeeded)
                {
                    _logger.LogError(
                        "Failed to seed SuperAdmin user: {Errors}",
                        string.Join("; ", createResult.Errors.Select(e => e.Description)));
                    return;
                }

                _logger.LogInformation("Seeded initial SuperAdmin account for {Email}. Remove SeedAdmin settings now.", seedEmail);
            }

            if (!await _userManager.IsInRoleAsync(user, CD.SUPER_ADMIN))
            {
                var roleResult = await _userManager.AddToRoleAsync(user, CD.SUPER_ADMIN);
                if (!roleResult.Succeeded)
                {
                    _logger.LogError(
                        "Failed to assign SuperAdmin role: {Errors}",
                        string.Join("; ", roleResult.Errors.Select(e => e.Description)));
                }
            }
        }

        /// <summary>
        /// Creates Identity accounts for seeded gyms that have no admin user yet and for
        /// customer profile rows that have no linked login account. Uses a random, unguessable
        /// password so no demo credentials are hardcoded in source control.
        /// </summary>
        private async Task EnsureSeededAccountsAsync()
        {
            // Gym admin usernames must always be generated from the gym names (never the email address,
            // because email has its own field) with spaces removed. This keeps existing data in sync on startup,
            // including older rows whose username still contained spaces.
            var linkedGyms = await _context.Gyms
                .Where(g => g.AdminUserId != null && g.AdminUserId != "")
                .OrderBy(g => g.Id)
                .ToListAsync();

            foreach (var gym in linkedGyms)
            {
                var preferredUserName = GymUserNameHelper.FromGymName(gym.Name);
                if (string.IsNullOrWhiteSpace(preferredUserName))
                    continue;

                var admin = await _userManager.FindByIdAsync(gym.AdminUserId!);
                if (admin == null)
                    continue;

                var targetUserName = await GymUserNameHelper.MakeUniqueAsync(_userManager, preferredUserName, admin.Id);
                if (string.Equals(admin.UserName, targetUserName, StringComparison.Ordinal))
                    continue;

                admin.UserName = targetUserName;
                var syncResult = await _userManager.UpdateAsync(admin);
                if (!syncResult.Succeeded)
                {
                    _logger.LogWarning(
                        "Could not sync admin username for gym {GymId} to {UserName}: {Errors}",
                        gym.Id, targetUserName, string.Join("; ", syncResult.Errors.Select(e => e.Description)));
                }
            }

            // Gym admin accounts (username is generated from the gym name without spaces; email/phone/name are shared with the gym data).
            var gymsWithoutAdmin = await _context.Gyms
                .Include(g => g.GymPhones)
                .Where(g => g.AdminUserId == null || g.AdminUserId == "")
                .OrderBy(g => g.Id)
                .ToListAsync();

            foreach (var gym in gymsWithoutAdmin)
            {
                var email = (gym.Email ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(email))
                    continue;

                var user = await _userManager.FindByEmailAsync(email);
                if (user != null)
                {
                    // Never take over an account that belongs to another role or another gym.
                    var alreadyAdminOfGym = await _context.Gyms.AnyAsync(g => g.AdminUserId == user.Id && g.Id != gym.Id);
                    var existingRoles = await _userManager.GetRolesAsync(user);
                    if (alreadyAdminOfGym || existingRoles.Any(r => r != CD.GYM_ADMIN))
                    {
                        _logger.LogWarning("Skipped linking gym {GymId} to existing account {Email} because it is already in use.", gym.Id, email);
                        continue;
                    }
                }
                else
                {
                    var preferredUserName = string.IsNullOrWhiteSpace(gym.Name)
                        ? email
                        : GymUserNameHelper.FromGymName(gym.Name);
                    var userName = await GymUserNameHelper.MakeUniqueAsync(_userManager, preferredUserName);
                    user = new ApplicationUser
                    {
                        FullName = gym.Name,
                        UserName = userName,
                        Email = email,
                        PhoneNumber = gym.GymPhones.Select(p => p.Phone).FirstOrDefault(p => !string.IsNullOrWhiteSpace(p)),
                        EmailConfirmed = true
                    };

                    var createResult = await _userManager.CreateAsync(user, GenerateRandomPassword());
                    if (!createResult.Succeeded)
                    {
                        _logger.LogWarning(
                            "Could not create admin account for seeded gym {GymId} ({Email}): {Errors}",
                            gym.Id, email, string.Join("; ", createResult.Errors.Select(e => e.Description)));
                        continue;
                    }
                }

                if (!await _userManager.IsInRoleAsync(user, CD.GYM_ADMIN))
                {
                    var roleResult = await _userManager.AddToRoleAsync(user, CD.GYM_ADMIN);
                    if (!roleResult.Succeeded)
                    {
                        _logger.LogWarning(
                            "Could not assign GymAdmin role to {Email}: {Errors}",
                            email, string.Join("; ", roleResult.Errors.Select(e => e.Description)));
                        continue;
                    }
                }

                gym.AdminUserId = user.Id;
                await _context.SaveChangesAsync();
            }

            // Customer login accounts for demo customer profiles that have no user yet.
            var customersWithoutUser = await _context.Customers
                .Where(c => c.UserId == null || c.UserId == "")
                .OrderBy(c => c.Id)
                .ToListAsync();

            foreach (var customer in customersWithoutUser)
            {
                var email = (customer.Email ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(email))
                    continue;

                var user = await _userManager.FindByEmailAsync(email);
                if (user == null)
                {
                    var userName = await GymUserNameHelper.MakeUniqueAsync(_userManager, email);
                    user = new ApplicationUser
                    {
                        FullName = $"{customer.FName} {customer.LName}".Trim(),
                        UserName = userName,
                        Email = email,
                        PhoneNumber = customer.Phone,
                        EmailConfirmed = true
                    };

                    var createResult = await _userManager.CreateAsync(user, GenerateRandomPassword());
                    if (!createResult.Succeeded)
                    {
                        _logger.LogWarning(
                            "Could not create login for demo customer {CustomerId} ({Email}): {Errors}",
                            customer.Id, email, string.Join("; ", createResult.Errors.Select(e => e.Description)));
                        continue;
                    }
                }
                else
                {
                    var existingRoles = await _userManager.GetRolesAsync(user);
                    if (existingRoles.Any(r => r != CD.CUSTOMER))
                    {
                        _logger.LogWarning("Skipped linking demo customer {CustomerId} to existing account {Email} because it has another role.", customer.Id, email);
                        continue;
                    }
                }

                if (!await _userManager.IsInRoleAsync(user, CD.CUSTOMER))
                {
                    var roleResult = await _userManager.AddToRoleAsync(user, CD.CUSTOMER);
                    if (!roleResult.Succeeded)
                    {
                        _logger.LogWarning(
                            "Could not assign Customer role to {Email}: {Errors}",
                            email, string.Join("; ", roleResult.Errors.Select(e => e.Description)));
                        continue;
                    }
                }

                customer.UserId = user.Id;
                await _context.SaveChangesAsync();
            }
        }

        private static string GenerateRandomPassword()
        {
            var bytes = System.Security.Cryptography.RandomNumberGenerator.GetBytes(18);
            return $"Gh#{Convert.ToHexString(bytes)}a1!";
        }
    }
}
