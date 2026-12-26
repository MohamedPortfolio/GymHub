using GymHub.ViewModel.GymAdmin;
using GymHub.ViewModel.SuperAdmin;

namespace GymHub.Areas.GymAdmin.Controllers
{
    [Area(CD.GYMADMIN_AREA)]
    [Authorize(Roles = CD.GYM_ADMIN)]
    public class SectionController : Controller
    {
        private const int DefaultPageSize = 10;

        private readonly IRepository<Section> _sectionRepository;
        private readonly IRepository<Gym> _gymRepository;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<SectionController> _logger;
        private readonly IWebHostEnvironment _environment;

        public SectionController(
            IRepository<Section> sectionRepository,
            IRepository<Gym> gymRepository,
            UserManager<ApplicationUser> userManager,
            ILogger<SectionController> logger,
            IWebHostEnvironment environment)
        {
            _sectionRepository = sectionRepository;
            _gymRepository = gymRepository;
            _userManager = userManager;
            _logger = logger;
            _environment = environment;
        }

        private string SectionImagesFolder =>
            Path.Combine(_environment.WebRootPath, "GymAdmin", "Images", "Section");

        private async Task<Gym?> GetCurrentGymAsync()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return null;

            return await _gymRepository.GetOneAsync(g => g.AdminUserId == userId);
        }

        [HttpGet]
        public async Task<IActionResult> Index(int page = 1, int pageSize = DefaultPageSize)
        {
            if (page < 1) page = 1;
            if (pageSize < 5 || pageSize > 100) pageSize = DefaultPageSize;

            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return View(new PagedResult<SectionVM> { Page = page, PageSize = pageSize });
            }

            var query = _sectionRepository.Query(isTracked: false)
                .Where(s => s.GymId == gym.Id)
                .OrderBy(s => s.Id);

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            if (totalPages > 0 && page > totalPages) page = totalPages;

            var sections = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var items = sections.Select(s => new SectionVM
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                MainImage = s.MainImage
            }).ToList();

            ViewBag.Pager = new PagerVM
            {
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                Area = CD.GYMADMIN_AREA,
                Controller = "Section",
                Action = "Index"
            };

            return View(new PagedResult<SectionVM>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            });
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

            if (!ImageUploadHelper.TryValidate(sectionVM.ImageFile, out var imageError))
                ModelState.AddModelError(nameof(sectionVM.ImageFile), imageError);

            if (!ModelState.IsValid)
            {
                return View(sectionVM);
            }

            string imageName = ImageUploadHelper.DefaultImageName;
            string? savedImageName = null;

            if (sectionVM.ImageFile is not null && sectionVM.ImageFile.Length > 0)
            {
                try
                {
                    savedImageName = await ImageUploadHelper.SaveAsync(sectionVM.ImageFile, SectionImagesFolder);
                    imageName = savedImageName;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to save section image.");
                    ModelState.AddModelError(nameof(sectionVM.ImageFile), "Unable to save the uploaded image. Please try again.");
                    return View(sectionVM);
                }
            }

            var section = new Section
            {
                Name = sectionVM.Name,
                Description = sectionVM.Description,
                MainImage = imageName,
                GymId = gym.Id
            };

            try
            {
                await _sectionRepository.AddAsync(section);
                await _sectionRepository.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create section.");
                ImageUploadHelper.Delete(SectionImagesFolder, savedImageName);
                ModelState.AddModelError(string.Empty, "Failed to create section. Please try again.");
                return View(sectionVM);
            }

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

            if (!ImageUploadHelper.TryValidate(sectionVM.ImageFile, out var imageError))
                ModelState.AddModelError(nameof(sectionVM.ImageFile), imageError);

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

            if (sectionVM.ImageFile is not null && sectionVM.ImageFile.Length > 0)
            {
                try
                {
                    newImageName = await ImageUploadHelper.SaveAsync(sectionVM.ImageFile, SectionImagesFolder);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to save section image for section {SectionId}.", sectionVM.Id);
                    ModelState.AddModelError(nameof(sectionVM.ImageFile), "Unable to save the uploaded image. Please try again.");
                    return View(sectionVM);
                }

                section.MainImage = newImageName;
            }

            try
            {
                _sectionRepository.Update(section);
                await _sectionRepository.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update section {SectionId}.", sectionVM.Id);
                ImageUploadHelper.Delete(SectionImagesFolder, newImageName);
                ModelState.AddModelError(string.Empty, "Failed to update section. Please try again.");
                return View(sectionVM);
            }

            if (newImageName != null)
            {
                ImageUploadHelper.Delete(SectionImagesFolder, oldImageName);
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

            ImageUploadHelper.Delete(SectionImagesFolder, imageName);

            TempData["Successful"] = "Section Deleted Successfully";
            return RedirectToAction(nameof(Index));
        }
    }
}
