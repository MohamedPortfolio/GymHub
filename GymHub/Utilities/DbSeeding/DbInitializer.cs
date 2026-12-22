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
        private readonly ILogger<DbInitializer> _logger;

        public DbInitializer(ApplicationDbContext context, RoleManager<IdentityRole> roleManager, UserManager<ApplicationUser> userManager, ILogger<DbInitializer> logger)
        {
            _context = context;
            _roleManager = roleManager;
            _userManager = userManager;
            _logger = logger;
        }

        public async Task InitializeAsync()
        {
            try
            {
                if (_context.Database.GetPendingMigrations().Any())
                {
                    _context.Database.Migrate();
                }

                if (!_roleManager.Roles.Any())
                {
                    await _roleManager.CreateAsync(new IdentityRole(CD.SUPER_ADMIN));
                    await _roleManager.CreateAsync(new IdentityRole(CD.GYM_ADMIN));
                    await _roleManager.CreateAsync(new IdentityRole(CD.EMPLOYEE));
                    await _roleManager.CreateAsync(new IdentityRole(CD.CUSTOMER));
                }

                var user = await _userManager.FindByEmailAsync("gymhub.eg@gmail.com");
                if (user == null)
                {
                    user = new ApplicationUser()
                    {
                        UserName = "GymHub",
                        Email = "gymhub.eg@gmail.com",
                        FullName = "GymHub",
                        EmailConfirmed = true,
                    };

                    var result = await _userManager.CreateAsync(user, "Gym_hub#$123894SwQ");
                    if (!result.Succeeded)
                    {
                        foreach (var error in result.Errors)
                            _logger.LogError(error.Description);
                        return;
                    }
                }

                if (!await _userManager.IsInRoleAsync(user, CD.SUPER_ADMIN))
                {
                    await _userManager.AddToRoleAsync(user, CD.SUPER_ADMIN);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
            }
        }
    }
}
