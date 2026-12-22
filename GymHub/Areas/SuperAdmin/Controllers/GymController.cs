using GymHub.ViewModel.SuperAdmin;

namespace GymHub.Areas.SuperAdmin.Controllers
{
    [Area(CD.SUPERADMIN_AREA)]
    [Authorize(Roles = CD.SUPER_ADMIN)]
    public class GymController : Controller
    {
        private readonly IRepository<Gym> _gymRepository;
        private readonly UserManager<ApplicationUser> _userManager;

        public GymController(IRepository<Gym> gymRepository, UserManager<ApplicationUser> userManager)
        {
            _gymRepository = gymRepository;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var gyms = await _gymRepository.Query()
                .Include(g => g.GymAdmin)
                .AsNoTracking()
                .ToListAsync();

            var gymsVM = gyms.Select(g => new GymVM
            {
                Id = g.Id,
                Name = g.Name,
                Email = g.Email,
                Description = g.Description,
                MainImage = g.MainImage,
                AdminUserId = g.AdminUserId,
                AdminUserName = g.GymAdmin?.UserName ?? g.GymAdmin?.Email
            }).ToList();

            return View(gymsVM);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new GymVM());
        }

        [HttpPost]
        public async Task<IActionResult> Create(GymVM vm)
        {
            if (string.IsNullOrWhiteSpace(vm.AdminFullName))
                ModelState.AddModelError(nameof(vm.AdminFullName), "Full name is required.");

            if (string.IsNullOrWhiteSpace(vm.AdminUserName))
                ModelState.AddModelError(nameof(vm.AdminUserName), "Username is required.");

            if (string.IsNullOrWhiteSpace(vm.AdminPhoneNumber))
                ModelState.AddModelError(nameof(vm.AdminPhoneNumber), "Phone number is required.");

            if (string.IsNullOrWhiteSpace(vm.AdminPassword))
                ModelState.AddModelError(nameof(vm.AdminPassword), "Password is required.");

            if (!ModelState.IsValid)
                return View(vm);

            if (await _userManager.FindByEmailAsync(vm.Email) != null)
            {
                ModelState.AddModelError(nameof(vm.Email), "This email is already registered.");
                return View(vm);
            }

            if (await _userManager.FindByNameAsync(vm.AdminUserName!) != null)
            {
                ModelState.AddModelError(nameof(vm.AdminUserName), "This username is already taken.");
                return View(vm);
            }

            var adminUser = new ApplicationUser
            {
                FullName = vm.AdminFullName!,
                UserName = vm.AdminUserName!,
                Email = vm.Email,
                PhoneNumber = vm.AdminPhoneNumber,
                EmailConfirmed = true
            };

            var createUserResult = await _userManager.CreateAsync(adminUser, vm.AdminPassword!);
            if (!createUserResult.Succeeded)
            {
                foreach (var error in createUserResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                return View(vm);
            }

            var roleResult = await _userManager.AddToRoleAsync(adminUser, CD.GYM_ADMIN);
            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(adminUser);
                foreach (var error in roleResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                return View(vm);
            }

            var gym = new Gym
            {
                Name = vm.Name,
                Email = vm.Email,
                Description = vm.Description,
                AdminUserId = adminUser.Id
            };

            string? savedFileName = null;
            if (vm.ImageFile != null && vm.ImageFile.Length > 0)
            {
                var imagesFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Admin", "images", "Gym");
                Directory.CreateDirectory(imagesFolder);

                savedFileName = $"{Guid.NewGuid()}{Path.GetExtension(vm.ImageFile.FileName)}";
                var filePath = Path.Combine(imagesFolder, savedFileName);

                await using var stream = System.IO.File.Create(filePath);
                await vm.ImageFile.CopyToAsync(stream);

                gym.MainImage = savedFileName;
            }

            try
            {
                await _gymRepository.AddAsync(gym);
                await _gymRepository.CommitAsync();
            }
            catch
            {
                await _userManager.DeleteAsync(adminUser);

                if (!string.IsNullOrEmpty(savedFileName))
                {
                    var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Admin", "images", "Gym", savedFileName);
                    if (System.IO.File.Exists(filePath))
                        System.IO.File.Delete(filePath);
                }

                ModelState.AddModelError(string.Empty, "Failed to create gym. Please try again.");
                return View(vm);
            }

            TempData["Successful"] = "Gym and Admin Account Created Successfully";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Update(int id)
        {
            var gym = await _gymRepository.Query()
                .Include(g => g.GymAdmin)
                .FirstOrDefaultAsync(g => g.Id == id);

            if (gym == null)
            {
                TempData["Error"] = "Gym Not Found";
                return RedirectToAction(nameof(Index));
            }

            var vm = new GymVM
            {
                Id = gym.Id,
                Name = gym.Name,
                Email = gym.Email,
                Description = gym.Description,
                MainImage = gym.MainImage,
                AdminUserId = gym.AdminUserId,
                AdminFullName = gym.GymAdmin?.FullName,
                AdminUserName = gym.GymAdmin?.UserName,
                AdminPhoneNumber = gym.GymAdmin?.PhoneNumber
            };

            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Update(GymVM vm)
        {
            if (string.IsNullOrWhiteSpace(vm.AdminFullName))
                ModelState.AddModelError(nameof(vm.AdminFullName), "Full name is required.");

            if (string.IsNullOrWhiteSpace(vm.AdminUserName))
                ModelState.AddModelError(nameof(vm.AdminUserName), "Username is required.");

            if (string.IsNullOrWhiteSpace(vm.AdminPhoneNumber))
                ModelState.AddModelError(nameof(vm.AdminPhoneNumber), "Phone number is required.");

            if (!ModelState.IsValid)
                return View(vm);

            var gymInDb = await _gymRepository.GetOneAsync(g => g.Id == vm.Id);
            if (gymInDb == null)
            {
                TempData["Error"] = "Gym Not Found";
                return RedirectToAction(nameof(Index));
            }

            if (!string.IsNullOrEmpty(gymInDb.AdminUserId))
            {
                var adminUser = await _userManager.FindByIdAsync(gymInDb.AdminUserId);
                if (adminUser != null)
                {
                    if (adminUser.Email != vm.Email)
                    {
                        var emailOwner = await _userManager.FindByEmailAsync(vm.Email);
                        if (emailOwner != null && emailOwner.Id != adminUser.Id)
                        {
                            ModelState.AddModelError(nameof(vm.Email), "This email is already registered.");
                            return View(vm);
                        }
                        await _userManager.SetEmailAsync(adminUser, vm.Email);
                    }

                    if (adminUser.UserName != vm.AdminUserName)
                    {
                        var nameOwner = await _userManager.FindByNameAsync(vm.AdminUserName!);
                        if (nameOwner != null && nameOwner.Id != adminUser.Id)
                        {
                            ModelState.AddModelError(nameof(vm.AdminUserName), "This username is already taken.");
                            return View(vm);
                        }
                        await _userManager.SetUserNameAsync(adminUser, vm.AdminUserName);
                    }

                    adminUser.FullName = vm.AdminFullName!;
                    adminUser.PhoneNumber = vm.AdminPhoneNumber;

                    var updateResult = await _userManager.UpdateAsync(adminUser);
                    if (!updateResult.Succeeded)
                    {
                        foreach (var error in updateResult.Errors)
                            ModelState.AddModelError(string.Empty, error.Description);

                        return View(vm);
                    }
                }
            }

            gymInDb.Name = vm.Name;
            gymInDb.Email = vm.Email;
            gymInDb.Description = vm.Description;

            if (vm.ImageFile != null && vm.ImageFile.Length > 0)
            {
                var imagesFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Admin", "images", "Gym");
                Directory.CreateDirectory(imagesFolder);

                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(vm.ImageFile.FileName)}";
                var filePath = Path.Combine(imagesFolder, fileName);

                await using var stream = System.IO.File.Create(filePath);
                await vm.ImageFile.CopyToAsync(stream);

                if (!string.IsNullOrEmpty(gymInDb.MainImage) &&
                    !gymInDb.MainImage.Equals("Default.png", StringComparison.OrdinalIgnoreCase))
                {
                    var oldFilePath = Path.Combine(imagesFolder, Path.GetFileName(gymInDb.MainImage));
                    if (System.IO.File.Exists(oldFilePath))
                    {
                        System.IO.File.Delete(oldFilePath);
                    }
                }

                gymInDb.MainImage = fileName;
            }

            _gymRepository.Update(gymInDb);
            await _gymRepository.CommitAsync();

            TempData["Successful"] = "Gym Updated Successfully";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var gym = await _gymRepository.GetOneAsync(g => g.Id == id);
            if (gym == null)
            {
                TempData["Error"] = "Gym Not Found";
                return RedirectToAction(nameof(Index));
            }

            var imageName = gym.MainImage;
            var adminUserId = gym.AdminUserId;

            try
            {
                _gymRepository.Remove(gym);
                await _gymRepository.CommitAsync();
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "Cannot delete this Gym because it has related records.";
                return RedirectToAction(nameof(Index));
            }

            if (!string.IsNullOrEmpty(adminUserId))
            {
                var adminUser = await _userManager.FindByIdAsync(adminUserId);
                if (adminUser != null)
                {
                    await _userManager.DeleteAsync(adminUser);
                }
            }

            if (!string.IsNullOrEmpty(imageName) && !imageName.Equals("Default.png", StringComparison.OrdinalIgnoreCase))
            {
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Admin", "images", "Gym", Path.GetFileName(imageName));
                if (System.IO.File.Exists(filePath))
                    System.IO.File.Delete(filePath);
            }

            TempData["Successful"] = "Gym Deleted Successfully";
            return RedirectToAction(nameof(Index));
        }
    }
}