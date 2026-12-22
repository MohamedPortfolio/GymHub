using GymHub.ViewModel.GymAdmin;

namespace GymHub.Areas.GymAdmin.Controllers
{
    [Area(CD.GYMADMIN_AREA)]
    [Authorize(Roles = CD.GYM_ADMIN)]
    public class SectionController : Controller
    {
        private readonly IRepository<Section> _sectionRepository;
        private readonly IRepository<Gym> _gymRepository;
        private readonly UserManager<ApplicationUser> _userManager;

        public SectionController(
            IRepository<Section> sectionRepository,
            IRepository<Gym> gymRepository,
            UserManager<ApplicationUser> userManager)
        {
            _sectionRepository = sectionRepository;
            _gymRepository = gymRepository;
            _userManager = userManager;
        }

        private async Task<Gym?> GetCurrentGymAsync()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return null;

            return await _gymRepository.GetOneAsync(g => g.AdminUserId == userId);
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return View(new List<SectionVM>());
            }

            var sections = await _sectionRepository.GetListAsync(s => s.GymId == gym.Id);

            var sectionVM = sections.Select(s => new SectionVM
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                MainImage = s.MainImage
            }).ToList();

            return View(sectionVM);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return RedirectToAction(nameof(Index));
            }

            return View(new SectionVM());
        }

        [HttpPost]
        public async Task<IActionResult> Create(SectionVM sectionVM)
        {
            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return RedirectToAction(nameof(Index));
            }

            if (!ModelState.IsValid)
            {
                return View(sectionVM);
            }

            string imageName = "Default.png";

            if (sectionVM.ImageFile != null && sectionVM.ImageFile.Length > 0)
            {
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "GymAdmin", "Images", "Section");
                Directory.CreateDirectory(uploadsFolder);

                imageName = $"{Guid.NewGuid()}{Path.GetExtension(sectionVM.ImageFile.FileName)}";
                var imagePath = Path.Combine(uploadsFolder, imageName);

                await using var fileStream = new FileStream(imagePath, FileMode.Create);
                await sectionVM.ImageFile.CopyToAsync(fileStream);
            }

            var section = new Section
            {
                Name = sectionVM.Name,
                Description = sectionVM.Description,
                MainImage = imageName,
                GymId = gym.Id
            };

            await _sectionRepository.AddAsync(section);
            await _sectionRepository.CommitAsync();

            TempData["Successful"] = "Section Created Successfully";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Update(int id)
        {
            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return RedirectToAction(nameof(Index));
            }

            var section = await _sectionRepository.GetOneAsync(s => s.Id == id && s.GymId == gym.Id);
            if (section == null)
            {
                TempData["Error"] = "Section Not Found";
                return RedirectToAction(nameof(Index));
            }

            var sectionVM = new SectionVM
            {
                Id = section.Id,
                Name = section.Name,
                Description = section.Description,
                MainImage = section.MainImage
            };

            return View(sectionVM);
        }

        [HttpPost]
        public async Task<IActionResult> Update(SectionVM sectionVM)
        {
            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return RedirectToAction(nameof(Index));
            }

            if (!ModelState.IsValid)
            {
                return View(sectionVM);
            }

            var section = await _sectionRepository.GetOneAsync(s => s.Id == sectionVM.Id && s.GymId == gym.Id);
            if (section == null)
            {
                TempData["Error"] = "Section Not Found";
                return RedirectToAction(nameof(Index));
            }

            section.Name = sectionVM.Name;
            section.Description = sectionVM.Description;

            string? newImageName = null;
            string? oldImageName = section.MainImage;

            if (sectionVM.ImageFile != null && sectionVM.ImageFile.Length > 0)
            {
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "GymAdmin", "Images", "Section");
                Directory.CreateDirectory(uploadsFolder);

                newImageName = $"{Guid.NewGuid()}{Path.GetExtension(sectionVM.ImageFile.FileName)}";
                var imagePath = Path.Combine(uploadsFolder, newImageName);

                await using var fileStream = new FileStream(imagePath, FileMode.Create);
                await sectionVM.ImageFile.CopyToAsync(fileStream);

                section.MainImage = newImageName;
            }

            _sectionRepository.Update(section);
            await _sectionRepository.CommitAsync();

            if (newImageName != null && !string.IsNullOrEmpty(oldImageName) && !oldImageName.Equals("Default.png", StringComparison.OrdinalIgnoreCase))
            {
                var oldImagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "GymAdmin", "Images", "Section", Path.GetFileName(oldImageName));
                if (System.IO.File.Exists(oldImagePath))
                {
                    System.IO.File.Delete(oldImagePath);
                }
            }

            TempData["Successful"] = "Section Updated Successfully";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return RedirectToAction(nameof(Index));
            }

            var section = await _sectionRepository.GetOneAsync(s => s.Id == id && s.GymId == gym.Id);
            if (section == null)
            {
                TempData["Error"] = "Section Not Found";
                return RedirectToAction(nameof(Index));
            }

            var imageName = section.MainImage;

            try
            {
                _sectionRepository.Remove(section);
                await _sectionRepository.CommitAsync();
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "Cannot delete this Section because it has related records.";
                return RedirectToAction(nameof(Index));
            }

            if (!string.IsNullOrEmpty(imageName) && !imageName.Equals("Default.png", StringComparison.OrdinalIgnoreCase))
            {
                var imagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "GymAdmin", "Images", "Section", Path.GetFileName(imageName));
                if (System.IO.File.Exists(imagePath))
                {
                    System.IO.File.Delete(imagePath);
                }
            }

            TempData["Successful"] = "Section Deleted Successfully";
            return RedirectToAction(nameof(Index));
        }
    }
}