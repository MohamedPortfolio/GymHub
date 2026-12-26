using GymHub.ViewModel.GymAdmin;
using GymHub.ViewModel.SuperAdmin;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GymHub.Areas.GymAdmin.Controllers
{
    [Area(CD.GYMADMIN_AREA)]
    [Authorize(Roles = CD.GYM_ADMIN)]
    public class CoachController : Controller
    {
        private const int DefaultPageSize = 10;

        private readonly IRepository<Coach> _coachRepository;
        private readonly IRepository<Section> _sectionRepository;
        private readonly IRepository<Gym> _gymRepository;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<CoachController> _logger;
        private readonly IWebHostEnvironment _environment;

        public CoachController(
            IRepository<Coach> coachRepository,
            IRepository<Section> sectionRepository,
            IRepository<Gym> gymRepository,
            UserManager<ApplicationUser> userManager,
            ILogger<CoachController> logger,
            IWebHostEnvironment environment)
        {
            _coachRepository = coachRepository;
            _sectionRepository = sectionRepository;
            _gymRepository = gymRepository;
            _userManager = userManager;
            _logger = logger;
            _environment = environment;
        }

        private string CoachImagesFolder =>
            Path.Combine(_environment.WebRootPath, "GymAdmin", "Images", "Coach");

        private async Task<Gym?> GetCurrentGymAsync()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return null;

            return await _gymRepository.GetOneAsync(g => g.AdminUserId == userId);
        }

        private async Task<List<SelectListItem>> GetSectionsAsync(int gymId, int? selectedSectionId = null)
        {
            var sections = await _sectionRepository.GetListAsync(s => s.GymId == gymId);
            return sections.Select(s => new SelectListItem
            {
                Value = s.Id.ToString(),
                Text = s.Name,
                Selected = selectedSectionId.HasValue && s.Id == selectedSectionId.Value
            }).ToList();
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
                return View(new PagedResult<CoachVM> { Page = page, PageSize = pageSize });
            }

            var query = _coachRepository.Query(isTracked: false)
                .Include(c => c.Section)
                .Where(c => c.Section.GymId == gym.Id)
                .OrderBy(c => c.Id);

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            if (totalPages > 0 && page > totalPages) page = totalPages;

            var coaches = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var items = coaches.Select(c => new CoachVM
            {
                Id = c.Id,
                FName = c.FName,
                LName = c.LName,
                Bio = c.Bio,
                Price = c.Price,
                MainImage = c.MainImage,
                Status = c.Status,
                SectionId = c.SectionId,
                SectionName = c.Section != null ? c.Section.Name : "Not Found"
            }).ToList();

            ViewBag.Pager = new PagerVM
            {
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                Area = CD.GYMADMIN_AREA,
                Controller = "Coach",
                Action = "Index"
            };

            return View(new PagedResult<CoachVM>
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

            var coachVM = new CoachVM
            {
                Sections = await GetSectionsAsync(gym.Id)
            };

            return View(coachVM);
        }

        [HttpPost]
        public async Task<IActionResult> Create(CoachVM coachVM)
        {
            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return RedirectToAction(nameof(Index));
            }

            if (coachVM.SectionId <= 0 || !await _sectionRepository.AnyAsync(s => s.Id == coachVM.SectionId && s.GymId == gym.Id))
            {
                ModelState.AddModelError("SectionId", "Please select an existing Section.");
            }

            if (!ImageUploadHelper.TryValidate(coachVM.ImageFile, out var imageError))
            {
                ModelState.AddModelError(nameof(coachVM.ImageFile), imageError);
            }

            if (!ModelState.IsValid)
            {
                coachVM.Sections = await GetSectionsAsync(gym.Id, coachVM.SectionId);
                return View(coachVM);
            }

            string imageName = ImageUploadHelper.DefaultImageName;
            string? savedImageName = null;
            if (coachVM.ImageFile is not null && coachVM.ImageFile.Length > 0)
            {
                try
                {
                    savedImageName = await ImageUploadHelper.SaveAsync(coachVM.ImageFile, CoachImagesFolder);
                    imageName = savedImageName;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to save coach image.");
                    ModelState.AddModelError(nameof(coachVM.ImageFile), "Unable to save the uploaded image. Please try again.");
                    coachVM.Sections = await GetSectionsAsync(gym.Id, coachVM.SectionId);
                    return View(coachVM);
                }
            }

            var coach = new Coach
            {
                FName = coachVM.FName,
                LName = coachVM.LName,
                Bio = coachVM.Bio,
                Price = coachVM.Price,
                MainImage = imageName,
                Status = coachVM.Status,
                SectionId = coachVM.SectionId
            };

            try
            {
                await _coachRepository.AddAsync(coach);
                await _coachRepository.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create coach.");
                ImageUploadHelper.Delete(CoachImagesFolder, savedImageName);
                ModelState.AddModelError(string.Empty, "Failed to create coach. Please try again.");
                coachVM.Sections = await GetSectionsAsync(gym.Id, coachVM.SectionId);
                return View(coachVM);
            }

            TempData["Successful"] = "Coach Created Successfully";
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

            var coach = await _coachRepository.GetOneAsync(
                c => c.Id == id && c.Section.GymId == gym.Id,
                includes: [c => c.Section]);

            if (coach == null)
            {
                TempData["Error"] = "Coach Not Found";
                return RedirectToAction(nameof(Index));
            }

            var coachVM = new CoachVM
            {
                Id = coach.Id,
                FName = coach.FName,
                LName = coach.LName,
                Bio = coach.Bio,
                Price = coach.Price,
                MainImage = coach.MainImage,
                Status = coach.Status,
                SectionId = coach.SectionId,
                Sections = await GetSectionsAsync(gym.Id, coach.SectionId)
            };

            return View(coachVM);
        }

        [HttpPost]
        public async Task<IActionResult> Update(CoachVM coachVM)
        {
            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return RedirectToAction(nameof(Index));
            }

            if (coachVM.SectionId <= 0 || !await _sectionRepository.AnyAsync(s => s.Id == coachVM.SectionId && s.GymId == gym.Id))
            {
                ModelState.AddModelError("SectionId", "Please select an existing Section.");
            }

            if (!ImageUploadHelper.TryValidate(coachVM.ImageFile, out var imageError))
            {
                ModelState.AddModelError(nameof(coachVM.ImageFile), imageError);
            }

            if (!ModelState.IsValid)
            {
                coachVM.Sections = await GetSectionsAsync(gym.Id, coachVM.SectionId);
                return View(coachVM);
            }

            var coach = await _coachRepository.GetOneAsync(
                c => c.Id == coachVM.Id && c.Section.GymId == gym.Id,
                includes: [c => c.Section]);

            if (coach == null)
            {
                TempData["Error"] = "Coach Not Found";
                return RedirectToAction(nameof(Index));
            }

            coach.FName = coachVM.FName;
            coach.LName = coachVM.LName;
            coach.Bio = coachVM.Bio;
            coach.Price = coachVM.Price;
            coach.Status = coachVM.Status;
            coach.SectionId = coachVM.SectionId;

            string? newImageName = null;
            string? oldImageName = coach.MainImage;

            if (coachVM.ImageFile is not null && coachVM.ImageFile.Length > 0)
            {
                try
                {
                    newImageName = await ImageUploadHelper.SaveAsync(coachVM.ImageFile, CoachImagesFolder);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to save coach image for coach {CoachId}.", coachVM.Id);
                    ModelState.AddModelError(nameof(coachVM.ImageFile), "Unable to save the uploaded image. Please try again.");
                    coachVM.Sections = await GetSectionsAsync(gym.Id, coachVM.SectionId);
                    return View(coachVM);
                }

                coach.MainImage = newImageName;
            }

            try
            {
                _coachRepository.Update(coach);
                await _coachRepository.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update coach {CoachId}.", coachVM.Id);
                ImageUploadHelper.Delete(CoachImagesFolder, newImageName);
                ModelState.AddModelError(string.Empty, "Failed to update coach. Please try again.");
                coachVM.Sections = await GetSectionsAsync(gym.Id, coachVM.SectionId);
                return View(coachVM);
            }

            if (newImageName != null)
            {
                ImageUploadHelper.Delete(CoachImagesFolder, oldImageName);
            }

            TempData["Successful"] = "Coach Updated Successfully";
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

            var coach = await _coachRepository.GetOneAsync(
                c => c.Id == id && c.Section.GymId == gym.Id,
                includes: [c => c.Section]);

            if (coach == null)
            {
                TempData["Error"] = "Coach Not Found";
                return RedirectToAction(nameof(Index));
            }

            var imageName = coach.MainImage;

            try
            {
                _coachRepository.Remove(coach);
                await _coachRepository.CommitAsync();
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "Cannot delete this Coach because it has related records.";
                return RedirectToAction(nameof(Index));
            }

            ImageUploadHelper.Delete(CoachImagesFolder, imageName);

            TempData["Successful"] = "Coach Deleted Successfully";
            return RedirectToAction(nameof(Index));
        }
    }
}
