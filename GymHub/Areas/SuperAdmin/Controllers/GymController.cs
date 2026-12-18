using Microsoft.AspNetCore.Mvc.Rendering;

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

        private async Task<List<SelectListItem>> GetGymAdminsAsync()
        {
            var admins = await _userManager.GetUsersInRoleAsync(CD.GYM_ADMIN);
            return admins.Select(u => new SelectListItem
            {
                Value = u.Id,
                Text = u.UserName ?? u.Email ?? u.FullName
            }).ToList();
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
        public async Task<IActionResult> Create()
        {
            var vm = new GymVM
            {
                Admins = await GetGymAdminsAsync()
            };
            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Create(GymVM vm)
        {
            if (!ModelState.IsValid)
            {
                vm.Admins = await GetGymAdminsAsync();
                return View(vm);
            }

            var gym = new Gym
            {
                Name = vm.Name,
                Email = vm.Email,
                Description = vm.Description,
                AdminUserId = string.IsNullOrEmpty(vm.AdminUserId) ? null : vm.AdminUserId
            };

            if (vm.ImageFile != null && vm.ImageFile.Length > 0)
            {
                var imagesFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Admin", "images", "Gym");
                Directory.CreateDirectory(imagesFolder);

                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(vm.ImageFile.FileName)}";
                var filePath = Path.Combine(imagesFolder, fileName);

                await using var stream = System.IO.File.Create(filePath);
                await vm.ImageFile.CopyToAsync(stream);

                gym.MainImage = fileName;
            }

            await _gymRepository.AddAsync(gym);
            await _gymRepository.CommitAsync();

            TempData["Successful"] = "Gym Created Successfully";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Update(int id)
        {
            var gym = await _gymRepository.GetOneAsync(g => g.Id == id);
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
                Admins = await GetGymAdminsAsync()
            };

            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Update(GymVM vm)
        {
            if (!ModelState.IsValid)
            {
                vm.Admins = await GetGymAdminsAsync();
                return View(vm);
            }

            var gymInDb = await _gymRepository.GetOneAsync(g => g.Id == vm.Id);
            if (gymInDb == null)
            {
                TempData["Error"] = "Gym Not Found";
                return RedirectToAction(nameof(Index));
            }

            gymInDb.Name = vm.Name;
            gymInDb.Email = vm.Email;
            gymInDb.Description = vm.Description;
            gymInDb.AdminUserId = string.IsNullOrEmpty(vm.AdminUserId) ? null : vm.AdminUserId;

            if (vm.ImageFile != null && vm.ImageFile.Length > 0)
            {
                var imagesFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Admin", "images", "Gym");
                Directory.CreateDirectory(imagesFolder);

                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(vm.ImageFile.FileName)}";
                var filePath = Path.Combine(imagesFolder, fileName);

                await using var stream = System.IO.File.Create(filePath);
                await vm.ImageFile.CopyToAsync(stream);

                if (!string.IsNullOrEmpty(gymInDb.MainImage))
                {
                    var oldFilePath = Path.Combine(imagesFolder, gymInDb.MainImage);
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

            if (!string.IsNullOrEmpty(gym.MainImage))
            {
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Admin", "images", "Gym", gym.MainImage);
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }
            }

            _gymRepository.Remove(gym);
            await _gymRepository.CommitAsync();

            TempData["Successful"] = "Gym Deleted Successfully";
            return RedirectToAction(nameof(Index));
        }
    }

}
