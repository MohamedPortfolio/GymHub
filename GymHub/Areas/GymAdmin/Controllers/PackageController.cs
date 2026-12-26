using GymHub.ViewModel.GymAdmin;
using GymHub.ViewModel.SuperAdmin;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GymHub.Areas.GymAdmin.Controllers
{
    [Area(CD.GYMADMIN_AREA)]
    [Authorize(Roles = CD.GYM_ADMIN)]
    public class PackageController : Controller
    {
        private const int DefaultPageSize = 10;

        private readonly IRepository<Package> _packageRepository;
        private readonly IRepository<Section> _sectionRepository;
        private readonly IRepository<Gym> _gymRepository;
        private readonly UserManager<ApplicationUser> _userManager;

        public PackageController(
            IRepository<Package> packageRepository,
            IRepository<Section> sectionRepository,
            IRepository<Gym> gymRepository,
            UserManager<ApplicationUser> userManager)
        {
            _packageRepository = packageRepository;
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
                return View(new PagedResult<PackageVM> { Page = page, PageSize = pageSize });
            }

            var query = _packageRepository.Query(isTracked: false)
                .Include(p => p.Section)
                .Where(p => p.Section.GymId == gym.Id)
                .OrderBy(p => p.Id);

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            if (totalPages > 0 && page > totalPages) page = totalPages;

            var packages = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var items = packages.Select(p => new PackageVM
            {
                Id = p.Id,
                Title = p.Title,
                Price = p.Price,
                Status = p.Status,
                Invitation = p.Invitation,
                Freeze = p.Freeze,
                Massage = p.Massage,
                Spa = p.Spa,
                Duration = p.Duration,
                SectionId = p.SectionId,
                SectionName = p.Section != null ? p.Section.Name : "Not Found"
            }).ToList();

            ViewBag.Pager = new PagerVM
            {
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                Area = CD.GYMADMIN_AREA,
                Controller = "Package",
                Action = "Index"
            };

            return View(new PagedResult<PackageVM>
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

            var packageVM = new PackageVM
            {
                Sections = await GetSectionsAsync(gym.Id)
            };

            return View(packageVM);
        }

        [HttpPost]
        public async Task<IActionResult> Create(PackageVM packageVM)
        {
            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return RedirectToAction(nameof(Index));
            }

            if (packageVM.SectionId <= 0 || !await _sectionRepository.AnyAsync(s => s.Id == packageVM.SectionId && s.GymId == gym.Id))
            {
                ModelState.AddModelError("SectionId", "Please select an existing Section.");
            }

            if (!ModelState.IsValid)
            {
                packageVM.Sections = await GetSectionsAsync(gym.Id, packageVM.SectionId);
                return View(packageVM);
            }

            var package = new Package
            {
                Title = packageVM.Title,
                Price = packageVM.Price,
                Status = packageVM.Status,
                Invitation = packageVM.Invitation,
                Freeze = packageVM.Freeze,
                Massage = packageVM.Massage,
                Spa = packageVM.Spa,
                Duration = packageVM.Duration,
                SectionId = packageVM.SectionId
            };

            await _packageRepository.AddAsync(package);
            await _packageRepository.CommitAsync();

            TempData["Successful"] = "Package Created Successfully";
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

            var package = await _packageRepository.GetOneAsync(
                p => p.Id == id && p.Section.GymId == gym.Id,
                includes: [p => p.Section]);

            if (package == null)
            {
                TempData["Error"] = "Package Not Found";
                return RedirectToAction(nameof(Index));
            }

            var packageVM = new PackageVM
            {
                Id = package.Id,
                Title = package.Title,
                Price = package.Price,
                Status = package.Status,
                Invitation = package.Invitation,
                Freeze = package.Freeze,
                Massage = package.Massage,
                Spa = package.Spa,
                Duration = package.Duration,
                SectionId = package.SectionId,
                Sections = await GetSectionsAsync(gym.Id, package.SectionId)
            };

            return View(packageVM);
        }

        [HttpPost]
        public async Task<IActionResult> Update(PackageVM packageVM)
        {
            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return RedirectToAction(nameof(Index));
            }

            if (packageVM.SectionId <= 0 || !await _sectionRepository.AnyAsync(s => s.Id == packageVM.SectionId && s.GymId == gym.Id))
            {
                ModelState.AddModelError("SectionId", "Please select an existing Section.");
            }

            if (!ModelState.IsValid)
            {
                packageVM.Sections = await GetSectionsAsync(gym.Id, packageVM.SectionId);
                return View(packageVM);
            }

            var package = await _packageRepository.GetOneAsync(
                p => p.Id == packageVM.Id && p.Section.GymId == gym.Id,
                includes: [p => p.Section]);

            if (package == null)
            {
                TempData["Error"] = "Package Not Found";
                return RedirectToAction(nameof(Index));
            }

            package.Title = packageVM.Title;
            package.Price = packageVM.Price;
            package.Status = packageVM.Status;
            package.Invitation = packageVM.Invitation;
            package.Freeze = packageVM.Freeze;
            package.Massage = packageVM.Massage;
            package.Spa = packageVM.Spa;
            package.Duration = packageVM.Duration;
            package.SectionId = packageVM.SectionId;

            _packageRepository.Update(package);
            await _packageRepository.CommitAsync();

            TempData["Successful"] = "Package Updated Successfully";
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

            var package = await _packageRepository.GetOneAsync(
                p => p.Id == id && p.Section.GymId == gym.Id,
                includes: [p => p.Section]);

            if (package == null)
            {
                TempData["Error"] = "Package Not Found";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _packageRepository.Remove(package);
                await _packageRepository.CommitAsync();
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "Cannot delete this Package because it has related records.";
                return RedirectToAction(nameof(Index));
            }

            TempData["Successful"] = "Package Deleted Successfully";
            return RedirectToAction(nameof(Index));
        }
    }
}