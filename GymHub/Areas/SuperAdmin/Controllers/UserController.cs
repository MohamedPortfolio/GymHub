using Microsoft.AspNetCore.Authorization;
namespace GymHub.Areas.SuperAdmin.Controllers
{
    [Area(CD.SUPERADMIN_AREA)]
    [Authorize(Roles = CD.SUPER_ADMIN)]
    public class UserController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IRepository<Gym> _gymRepository;
        public UserController(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager, IRepository<Gym> gymRepositpry)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _gymRepository = gymRepositpry;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? role = null)
        {
            var gyms = await _gymRepository.GetListAsync();
            var users = string.IsNullOrEmpty(role)
                ? await _userManager.Users.ToListAsync()
                : (await _userManager.GetUsersInRoleAsync(role)).ToList();
            
            var usersVM = new List<AppUserVM>();
            foreach (var user in users)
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

            return View(usersVM);
        }

        [HttpPost]
        public async Task<IActionResult> LockUnLock(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user is null)
            {
                TempData["Error"] = "User Not Found";
                RedirectToAction(nameof(Index));
            }

            //Super Admin UnLock Always
            var superAdmin = await _userManager.IsInRoleAsync(user, CD.SUPER_ADMIN);
            if (superAdmin)
            {
                TempData["Error"] = "You Can't Lock Super Admin !";
                return RedirectToAction(nameof(Index));
            }

            //LockUnLock
            if (user.LockoutEnd == null || DateTimeOffset.UtcNow > user.LockoutEnd)
            {
                await _userManager.SetLockoutEndDateAsync(user, DateTime.UtcNow.AddDays(5));
                TempData["Successful"] = "User Locked Successfully";
            }
            else
            {
                await _userManager.SetLockoutEndDateAsync(user, null);
                TempData["Successful"] = "User Unlocked Successfully";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var vm = new AppUserVM
            {
                AvailableRoles = await _roleManager.Roles.Select(r => r.Name!).ToListAsync()
            };
            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Create(AppUserVM appUserVM)
        {
            if (!ModelState.IsValid)
            {
                appUserVM.AvailableRoles = await _roleManager.Roles.Select(r => r.Name!).ToListAsync();
                return View(appUserVM);
            }
            var user = new ApplicationUser()
            {
                FullName = appUserVM.FullName,
                UserName = appUserVM.UserName,
                PhoneNumber = appUserVM.PhoneNumber,
                Email = appUserVM.Email,
                EmailConfirmed = true,
            };
            var result = await _userManager.CreateAsync(user, appUserVM.Password!);
            if (!result.Succeeded)
            {
                TempData["Error"] = string.Join("<br>", result.Errors.Select(e => e.Description));
                appUserVM.AvailableRoles = await _roleManager.Roles.Select(r => r.Name!).ToListAsync();
                return View(appUserVM);
            }
            if (appUserVM.Roles.Any())
            {
                await _userManager.AddToRolesAsync(user, appUserVM.Roles);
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

            var vm = new AppUserVM
            {
                Id = user.Id,
                FullName = user.FullName,
                UserName = user.UserName ?? string.Empty,
                PhoneNumber = user.PhoneNumber,
                Email = user.Email ?? string.Empty,
                Roles = (await _userManager.GetRolesAsync(user)).ToList(),
                AvailableRoles = await _roleManager.Roles.Select(r => r.Name!).ToListAsync()
            };

            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Update(AppUserVM appUserVM)
        {
            if (!ModelState.IsValid || string.IsNullOrEmpty(appUserVM.Id))
            {
                appUserVM.AvailableRoles = await _roleManager.Roles.Select(r => r.Name!).ToListAsync();
                return View(appUserVM);
            }

            var user = await _userManager.FindByIdAsync(appUserVM.Id);
            if (user is null)
            {
                TempData["Error"] = "User Not Found";
                return RedirectToAction(nameof(Index));
            }

            user.FullName = appUserVM.FullName;
            user.UserName = appUserVM.UserName;
            user.PhoneNumber = appUserVM.PhoneNumber;
            user.Email = appUserVM.Email;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                TempData["Error"] = string.Join("<br>", result.Errors.Select(e => e.Description));
                appUserVM.AvailableRoles = await _roleManager.Roles.Select(r => r.Name!).ToListAsync();
                return View(appUserVM);
            }

            var currentRoles = await _userManager.GetRolesAsync(user);
            await _userManager.RemoveFromRolesAsync(user, currentRoles);

            if (appUserVM.Roles.Any())
            {
                await _userManager.AddToRolesAsync(user, appUserVM.Roles);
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
            else if (user.Id == _userManager.GetUserId(User))
            {
                TempData["Error"] = "You can't delete Your Own Account.";
                return RedirectToAction(nameof(Index));
            }
            else if (await _userManager.IsInRoleAsync(user, CD.SUPER_ADMIN))
            {
                TempData["Error"] = "You can't delete a Super Admin.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var result = await _userManager.DeleteAsync(user);
                if (!result.Succeeded)
                {
                    TempData["Error"] = string.Join("<br>", result.Errors.Select(e => e.Description));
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
    }
}
