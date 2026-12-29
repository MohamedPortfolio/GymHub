using GymHub.ViewModel.GymAdmin;
using GymHub.ViewModel.SuperAdmin;

namespace GymHub.Areas.GymAdmin.Controllers
{
    [Area(CD.GYMADMIN_AREA)]
    [Authorize(Roles = CD.GYM_ADMIN)]
    public class BrandController : Controller
    {
        private const int DefaultPageSize = 10;

        private readonly IRepository<Brand> _brandRepository;
        private readonly IRepository<Gym> _gymRepository;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<BrandController> _logger;
        private readonly IWebHostEnvironment _environment;

        public BrandController(
            IRepository<Brand> brandRepository,
            IRepository<Gym> gymRepository,
            UserManager<ApplicationUser> userManager,
            ILogger<BrandController> logger,
            IWebHostEnvironment environment)
        {
            _brandRepository = brandRepository;
            _gymRepository = gymRepository;
            _userManager = userManager;
            _logger = logger;
            _environment = environment;
        }

        private string BrandImagesFolder =>
            Path.Combine(_environment.WebRootPath, "GymAdmin", "Images", "Brand");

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
                return View(new PagedResult<BrandVM> { Page = page, PageSize = pageSize });
            }

            var query = _brandRepository.Query(isTracked: false)
                .Where(b => b.GymId == gym.Id)
                .OrderBy(b => b.Id);

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            if (totalPages > 0 && page > totalPages) page = totalPages;

            var brands = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var items = brands.Select(b => new BrandVM
            {
                Id = b.Id,
                Name = b.Name,
                MainImage = b.MainImage,
                Status = b.Status
            }).ToList();

            ViewBag.Pager = new PagerVM
            {
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                Area = CD.GYMADMIN_AREA,
                Controller = "Brand",
                Action = "Index"
            };

            return View(new PagedResult<BrandVM>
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

            return View(new BrandVM());
        }

        [HttpPost]
        public async Task<IActionResult> Create(BrandVM brandVM)
        {
            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return RedirectToAction(nameof(Index));
            }

            brandVM.Name = brandVM.Name?.Trim() ?? string.Empty;

            if (!ImageUploadHelper.TryValidate(brandVM.ImageFile, out var imageError))
                ModelState.AddModelError(nameof(brandVM.ImageFile), imageError);

            if (!string.IsNullOrWhiteSpace(brandVM.Name) &&
                await _brandRepository.AnyAsync(b => b.GymId == gym.Id && b.Name.ToLower() == brandVM.Name.ToLower()))
            {
                ModelState.AddModelError(nameof(brandVM.Name), "A brand with this name already exists in your gym.");
            }

            if (!ModelState.IsValid)
                return View(brandVM);

            var brand = new Brand
            {
                Name = brandVM.Name,
                Status = brandVM.Status,
                GymId = gym.Id
            };

            string? savedFileName = null;
            try
            {
                if (brandVM.ImageFile is not null && brandVM.ImageFile.Length > 0)
                {
                    savedFileName = await ImageUploadHelper.SaveAsync(brandVM.ImageFile, BrandImagesFolder);
                    brand.MainImage = savedFileName;
                }

                await _brandRepository.AddAsync(brand);
                await _brandRepository.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create brand {BrandName}.", brandVM.Name);
                ImageUploadHelper.Delete(BrandImagesFolder, savedFileName);
                ModelState.AddModelError(string.Empty, "Failed to create brand. Please try again.");
                return View(brandVM);
            }

            TempData["Successful"] = "Brand Created Successfully";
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

            var brand = await _brandRepository.GetOneAsync(b => b.Id == id && b.GymId == gym.Id);
            if (brand == null)
            {
                TempData["Error"] = "Brand Not Found";
                return RedirectToAction(nameof(Index));
            }

            var vm = new BrandVM
            {
                Id = brand.Id,
                Name = brand.Name,
                MainImage = brand.MainImage,
                Status = brand.Status
            };

            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Update(BrandVM brandVM)
        {
            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return RedirectToAction(nameof(Index));
            }

            brandVM.Name = brandVM.Name?.Trim() ?? string.Empty;

            if (!ImageUploadHelper.TryValidate(brandVM.ImageFile, out var imageError))
                ModelState.AddModelError(nameof(brandVM.ImageFile), imageError);

            if (!string.IsNullOrWhiteSpace(brandVM.Name) &&
                await _brandRepository.AnyAsync(b => b.GymId == gym.Id && b.Id != brandVM.Id && b.Name.ToLower() == brandVM.Name.ToLower()))
            {
                ModelState.AddModelError(nameof(brandVM.Name), "A brand with this name already exists in your gym.");
            }

            if (!ModelState.IsValid)
                return View(brandVM);

            var brandInDb = await _brandRepository.GetOneAsync(b => b.Id == brandVM.Id && b.GymId == gym.Id);
            if (brandInDb == null)
            {
                TempData["Error"] = "Brand Not Found";
                return RedirectToAction(nameof(Index));
            }

            var oldImageName = brandInDb.MainImage;
            string? newImageName = null;

            if (brandVM.ImageFile is not null && brandVM.ImageFile.Length > 0)
            {
                try
                {
                    newImageName = await ImageUploadHelper.SaveAsync(brandVM.ImageFile, BrandImagesFolder);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to save image for brand {BrandId}.", brandVM.Id);
                    ModelState.AddModelError(nameof(brandVM.ImageFile), "Unable to save the uploaded image. Please try again.");
                    return View(brandVM);
                }
            }

            brandInDb.Name = brandVM.Name;
            brandInDb.Status = brandVM.Status;
            if (newImageName != null)
            {
                brandInDb.MainImage = newImageName;
            }

            try
            {
                _brandRepository.Update(brandInDb);
                await _brandRepository.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update brand {BrandId}.", brandVM.Id);
                ImageUploadHelper.Delete(BrandImagesFolder, newImageName);
                ModelState.AddModelError(string.Empty, "Failed to update brand. Please try again.");
                return View(brandVM);
            }

            // Delete the old image only after a successful commit.
            if (newImageName != null)
            {
                ImageUploadHelper.Delete(BrandImagesFolder, oldImageName);
            }

            TempData["Successful"] = "Brand Updated Successfully";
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

            var brand = await _brandRepository.GetOneAsync(b => b.Id == id && b.GymId == gym.Id);
            if (brand == null)
            {
                TempData["Error"] = "Brand Not Found";
                return RedirectToAction(nameof(Index));
            }

            var imageName = brand.MainImage;

            try
            {
                _brandRepository.Remove(brand);
                await _brandRepository.CommitAsync();
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "Cannot delete this Brand because it is used by one or more products.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete brand {BrandId}.", id);
                TempData["Error"] = "Failed to delete this Brand. Please try again.";
                return RedirectToAction(nameof(Index));
            }

            // Delete the file only after the row has been removed successfully.
            ImageUploadHelper.Delete(BrandImagesFolder, imageName);

            TempData["Successful"] = "Brand Deleted Successfully";
            return RedirectToAction(nameof(Index));
        }
    }
}
