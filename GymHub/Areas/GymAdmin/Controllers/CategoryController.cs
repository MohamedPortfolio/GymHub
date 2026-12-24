using GymHub.ViewModel.GymAdmin;
using GymHub.ViewModel.SuperAdmin;

namespace GymHub.Areas.GymAdmin.Controllers
{
    [Area(CD.GYMADMIN_AREA)]
    [Authorize(Roles = CD.GYM_ADMIN)]
    public class CategoryController : Controller
    {
        private const int DefaultPageSize = 10;

        private readonly IRepository<Category> _categoryRepository;
        private readonly IRepository<Gym> _gymRepository;
        private readonly UserManager<ApplicationUser> _userManager;

        public CategoryController(
            IRepository<Category> categoryRepository,
            IRepository<Gym> gymRepository,
            UserManager<ApplicationUser> userManager)
        {
            _categoryRepository = categoryRepository;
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
        public async Task<IActionResult> Index(int page = 1, int pageSize = DefaultPageSize)
        {
            if (page < 1) page = 1;
            if (pageSize < 5 || pageSize > 100) pageSize = DefaultPageSize;

            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return View(new PagedResult<CategoryVM> { Page = page, PageSize = pageSize });
            }

            var query = _categoryRepository.Query(isTracked: false)
                .Where(c => c.GymId == gym.Id)
                .OrderBy(c => c.Id);

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            if (totalPages > 0 && page > totalPages) page = totalPages;

            var categories = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var items = categories.Select(c => new CategoryVM
            {
                Id = c.Id,
                Title = c.Title,
                Status = c.Status
            }).ToList();

            ViewBag.Pager = new PagerVM
            {
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                Area = CD.GYMADMIN_AREA,
                Controller = "Category",
                Action = "Index"
            };

            return View(new PagedResult<CategoryVM>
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

            return View(new CategoryVM());
        }

        [HttpPost]
        public async Task<IActionResult> Create(CategoryVM vm)
        {
            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return RedirectToAction(nameof(Index));
            }

            vm.Title = vm.Title?.Trim() ?? string.Empty;

            if (!string.IsNullOrWhiteSpace(vm.Title) &&
                await _categoryRepository.AnyAsync(c => c.GymId == gym.Id && c.Title.ToLower() == vm.Title.ToLower()))
            {
                ModelState.AddModelError(nameof(vm.Title), "A category with this title already exists in your gym.");
            }

            if (!ModelState.IsValid)
                return View(vm);

            var category = new Category
            {
                Title = vm.Title,
                Status = vm.Status,
                GymId = gym.Id
            };

            await _categoryRepository.AddAsync(category);
            await _categoryRepository.CommitAsync();

            TempData["Successful"] = "Category Created Successfully";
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

            var category = await _categoryRepository.GetOneAsync(c => c.Id == id && c.GymId == gym.Id);
            if (category == null)
            {
                TempData["Error"] = "Category Not Found";
                return RedirectToAction(nameof(Index));
            }

            var vm = new CategoryVM
            {
                Id = category.Id,
                Title = category.Title,
                Status = category.Status
            };

            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Update(CategoryVM vm)
        {
            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return RedirectToAction(nameof(Index));
            }

            vm.Title = vm.Title?.Trim() ?? string.Empty;

            if (!string.IsNullOrWhiteSpace(vm.Title) &&
                await _categoryRepository.AnyAsync(c => c.GymId == gym.Id && c.Id != vm.Id && c.Title.ToLower() == vm.Title.ToLower()))
            {
                ModelState.AddModelError(nameof(vm.Title), "A category with this title already exists in your gym.");
            }

            if (!ModelState.IsValid)
                return View(vm);

            var categoryInDb = await _categoryRepository.GetOneAsync(c => c.Id == vm.Id && c.GymId == gym.Id);
            if (categoryInDb == null)
            {
                TempData["Error"] = "Category Not Found";
                return RedirectToAction(nameof(Index));
            }

            categoryInDb.Title = vm.Title;
            categoryInDb.Status = vm.Status;

            _categoryRepository.Update(categoryInDb);
            await _categoryRepository.CommitAsync();

            TempData["Successful"] = "Category Updated Successfully";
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

            var category = await _categoryRepository.GetOneAsync(c => c.Id == id && c.GymId == gym.Id);
            if (category == null)
            {
                TempData["Error"] = "Category Not Found";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _categoryRepository.Remove(category);
                await _categoryRepository.CommitAsync();
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "Cannot delete this Category because it is used by one or more products.";
                return RedirectToAction(nameof(Index));
            }

            TempData["Successful"] = "Category Deleted Successfully";
            return RedirectToAction(nameof(Index));
        }
    }
}
