using GymHub.Data;
using GymHub.ViewModel.SuperAdmin;

namespace GymHub.Areas.SuperAdmin.Controllers
{
    [Area(CD.SUPERADMIN_AREA)]
    [Authorize(Roles = CD.SUPER_ADMIN)]
    public class UserController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IRepository<Gym> _gymRepository;
        private readonly ApplicationDbContext _context;
        private readonly ILogger<UserController> _logger;

        public UserController(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IRepository<Gym> gymRepositpry,
            ApplicationDbContext context,
            ILogger<UserController> logger)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _gymRepository = gymRepositpry;
            _context = context;
            _logger = logger;
        }

        private const int DefaultPageSize = 10;

        [HttpGet]
        public async Task<IActionResult> Index(string? role = null, int page = 1, int pageSize = DefaultPageSize)
        {
            if (page < 1) page = 1;
            if (pageSize < 5 || pageSize > 100) pageSize = DefaultPageSize;

            role = string.IsNullOrWhiteSpace(role) ? null : role.Trim();
            if (role != null && !await _roleManager.RoleExistsAsync(role))
                role = null;

            List<ApplicationUser> users;
            if (role == null)
            {
                users = await _userManager.Users.AsNoTracking().ToListAsync();
            }
            else
            {
                users = (await _userManager.GetUsersInRoleAsync(role)).ToList();
            }

            users = users
                .OrderBy(u => u.FullName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(u => u.UserName, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var totalCount = users.Count;
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            if (totalPages > 0 && page > totalPages) page = totalPages;

            var pageUsers = users
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var pageUserIds = pageUsers.Select(u => u.Id).ToList();
            var gyms = await _gymRepository.Query(g => g.AdminUserId != null && pageUserIds.Contains(g.AdminUserId), isTracked: false)
                .AsNoTracking()
                .ToListAsync();

            var usersVM = new List<AppUserVM>();
            foreach (var user in pageUsers)
            {
                usersVM.Add(new AppUserVM
                {
                    Id = user.Id,
                    FullName = user.FullName,
                    UserName = user.UserName ?? string.Empty,
                    Email = user.Email ?? string.Empty,
                    PhoneNumber = user.PhoneNumber,
                    IsLocked = user.LockoutEnd != null && user.LockoutEnd > DateTimeOffset.UtcNow,
                    Roles = (await _userManager.GetRolesAsync(user)).ToList(),
                    GymName = gyms.FirstOrDefault(g => g.AdminUserId == user.Id)?.Name
                });
            }

            var vm = new PagedResult<AppUserVM>
            {
                Items = usersVM,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };

            var routeValues = new Dictionary<string, string>();
            if (role != null)
                routeValues["role"] = role;

            ViewBag.Pager = new PagerVM
            {
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                Area = CD.SUPERADMIN_AREA,
                Controller = "User",
                Action = "Index",
                RouteValues = routeValues
            };

            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> LockUnLock(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user is null)
            {
                TempData["Error"] = "User Not Found";
                return RedirectToAction(nameof(Index));
            }

            // Super Admin accounts can never be locked.
            var superAdmin = await _userManager.IsInRoleAsync(user, CD.SUPER_ADMIN);
            if (superAdmin)
            {
                TempData["Error"] = "You Can't Lock Super Admin !";
                return RedirectToAction(nameof(Index));
            }

            IdentityResult result;
            if (user.LockoutEnd == null || DateTimeOffset.UtcNow > user.LockoutEnd)
            {
                result = await _userManager.SetLockoutEndDateAsync(user, DateTime.UtcNow.AddDays(5));
                TempData["Successful"] = result.Succeeded ? "User Locked Successfully" : null;
            }
            else
            {
                result = await _userManager.SetLockoutEndDateAsync(user, null);
                TempData["Successful"] = result.Succeeded ? "User Unlocked Successfully" : null;
            }

            if (!result.Succeeded)
            {
                TempData.Remove("Successful");
                TempData["Error"] = FormatErrors(result);
            }

            return RedirectToAction(nameof(Index));
        }

        // Roles
        private static readonly string[] AllowedRoles = [/*CD.SUPER_ADMIN,*/ CD.EMPLOYEE];

        [HttpGet]
        public IActionResult Create()
        {
            var vm = new AppUserVM
            {
                AvailableRoles = AllowedRoles.ToList()
            };
            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Create(AppUserVM appUserVM)
        {
            if (!ModelState.IsValid)
            {
                appUserVM.AvailableRoles = AllowedRoles.ToList();
                return View(appUserVM);
            }

            var selectedRoles = appUserVM.Roles.Where(r => AllowedRoles.Contains(r)).ToList();
            if (!selectedRoles.Any())
            {
                TempData["Error"] = "Please select a valid role.";
                appUserVM.AvailableRoles = AllowedRoles.ToList();
                return View(appUserVM);
            }

            var user = new ApplicationUser
            {
                FullName = appUserVM.FullName,
                UserName = appUserVM.UserName,
                PhoneNumber = appUserVM.PhoneNumber,
                Email = appUserVM.Email,
                EmailConfirmed = true,
            };

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var result = await _userManager.CreateAsync(user, appUserVM.Password!);
                if (!result.Succeeded)
                {
                    await transaction.RollbackAsync();
                    TempData["Error"] = FormatErrors(result);
                    appUserVM.AvailableRoles = AllowedRoles.ToList();
                    return View(appUserVM);
                }

                var roleResult = await _userManager.AddToRolesAsync(user, selectedRoles);
                if (!roleResult.Succeeded)
                {
                    await transaction.RollbackAsync();
                    TempData["Error"] = FormatErrors(roleResult);
                    appUserVM.AvailableRoles = AllowedRoles.ToList();
                    return View(appUserVM);
                }

                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Failed to create user {Email}.", appUserVM.Email);
                ModelState.AddModelError(string.Empty, "Failed to create the user. Please try again.");
                appUserVM.AvailableRoles = AllowedRoles.ToList();
                return View(appUserVM);
            }

            TempData["Successful"] = "User Created Successfully";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Update(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user is null)
            {
                TempData["Error"] = "User Not Found";
                return RedirectToAction(nameof(Index));
            }

            var currentRoles = (await _userManager.GetRolesAsync(user)).ToList();
            if (currentRoles.Contains(CD.GYM_ADMIN) || currentRoles.Contains(CD.CUSTOMER))
            {
                TempData["Error"] = "This user must be managed from its own section.";
                return RedirectToAction(nameof(Index));
            }

            if (currentRoles.Contains(CD.SUPER_ADMIN))
            {
                TempData["Error"] = "Super Admin accounts cannot be modified from this screen.";
                return RedirectToAction(nameof(Index));
            }

            var vm = new AppUserVM
            {
                Id = user.Id,
                FullName = user.FullName,
                UserName = user.UserName ?? string.Empty,
                PhoneNumber = user.PhoneNumber,
                Email = user.Email ?? string.Empty,
                Roles = currentRoles,
                AvailableRoles = AllowedRoles.ToList()
            };

            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Update(AppUserVM appUserVM)
        {
            if (!ModelState.IsValid || string.IsNullOrEmpty(appUserVM.Id))
            {
                appUserVM.AvailableRoles = AllowedRoles.ToList();
                return View(appUserVM);
            }

            var user = await _userManager.FindByIdAsync(appUserVM.Id);
            if (user is null)
            {
                TempData["Error"] = "User Not Found";
                return RedirectToAction(nameof(Index));
            }

            var currentRoles = await _userManager.GetRolesAsync(user);
            if (currentRoles.Contains(CD.GYM_ADMIN) || currentRoles.Contains(CD.CUSTOMER))
            {
                TempData["Error"] = "This user must be managed from its own section.";
                return RedirectToAction(nameof(Index));
            }

            // Never allow editing another (or the current) Super Admin through this screen,
            // otherwise the only Super Admin could silently lose the role.
            if (currentRoles.Contains(CD.SUPER_ADMIN))
            {
                TempData["Error"] = "Super Admin accounts cannot be modified from this screen.";
                return RedirectToAction(nameof(Index));
            }

            var selectedRoles = appUserVM.Roles.Where(r => AllowedRoles.Contains(r)).ToList();
            if (!selectedRoles.Any())
            {
                TempData["Error"] = "Please select a valid role.";
                appUserVM.AvailableRoles = AllowedRoles.ToList();
                return View(appUserVM);
            }

            var rolesToAdd = selectedRoles.Except(currentRoles).ToList();
            var rolesToRemove = currentRoles.Except(selectedRoles).ToList();

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                user.FullName = appUserVM.FullName;
                user.UserName = appUserVM.UserName;
                user.PhoneNumber = appUserVM.PhoneNumber;
                user.Email = appUserVM.Email;

                var result = await _userManager.UpdateAsync(user);
                if (!result.Succeeded)
                {
                    await transaction.RollbackAsync();
                    TempData["Error"] = FormatErrors(result);
                    appUserVM.AvailableRoles = AllowedRoles.ToList();
                    return View(appUserVM);
                }

                if (rolesToAdd.Count > 0)
                {
                    var addResult = await _userManager.AddToRolesAsync(user, rolesToAdd);
                    if (!addResult.Succeeded)
                    {
                        await transaction.RollbackAsync();
                        TempData["Error"] = FormatErrors(addResult);
                        appUserVM.AvailableRoles = AllowedRoles.ToList();
                        return View(appUserVM);
                    }
                }

                if (rolesToRemove.Count > 0)
                {
                    var removeResult = await _userManager.RemoveFromRolesAsync(user, rolesToRemove);
                    if (!removeResult.Succeeded)
                    {
                        await transaction.RollbackAsync();
                        TempData["Error"] = FormatErrors(removeResult);
                        appUserVM.AvailableRoles = AllowedRoles.ToList();
                        return View(appUserVM);
                    }
                }

                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Failed to update user {UserId}.", appUserVM.Id);
                ModelState.AddModelError(string.Empty, "Failed to update the user. Please try again.");
                appUserVM.AvailableRoles = AllowedRoles.ToList();
                return View(appUserVM);
            }

            TempData["Successful"] = "User Updated Successfully";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> DeleteUser(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                TempData["Error"] = "User Not Found";
                return RedirectToAction(nameof(Index));
            }

            if (user.Id == _userManager.GetUserId(User))
            {
                TempData["Error"] = "You can't delete Your Own Account.";
                return RedirectToAction(nameof(Index));
            }

            if (await _userManager.IsInRoleAsync(user, CD.SUPER_ADMIN))
            {
                TempData["Error"] = "You can't delete a Super Admin.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var result = await _userManager.DeleteAsync(user);
                if (!result.Succeeded)
                {
                    TempData["Error"] = FormatErrors(result);
                }
                else
                {
                    TempData["Successful"] = "User Deleted Successfully";
                }
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "Can't delete this user because they are linked to existing data (Gym/Customer). Lock the account instead.";
            }

            return RedirectToAction(nameof(Index));
        }

        private static string FormatErrors(IdentityResult result) =>
            string.Join(" ", result.Errors.Select(e => e.Description));
    }
}
