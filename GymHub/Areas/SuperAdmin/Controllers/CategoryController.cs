using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymHub.Areas.SuperAdmin.Controllers
{
    [Area(CD.SUPERADMIN_AREA)]
    [Authorize(Roles = CD.SUPER_ADMIN)]
    public class CategoryController : Controller
    {
        private readonly IRepository<Category> _categoryRepository;

        public CategoryController(IRepository<Category> categoryRepository)
        {
            _categoryRepository = categoryRepository;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var categories = await _categoryRepository.GetListAsync();
            var categoriesVM = categories.Select(c => new CategoryVM
            {
                Id = c.Id,
                Title = c.Title,
                Status = c.Status
            }).ToList();

            return View(categoriesVM);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new CategoryVM());
        }

        [HttpPost]
        public async Task<IActionResult> Create(CategoryVM vm)
        {
            if (!ModelState.IsValid)
            {
                return View(vm);
            }

            var category = new Category
            {
                Title = vm.Title,
                Status = vm.Status
            };

            await _categoryRepository.AddAsync(category);
            await _categoryRepository.CommitAsync();

            TempData["Successful"] = "Category Created Successfully";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Update(int id)
        {
            var category = await _categoryRepository.GetOneAsync(c => c.Id == id);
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
            if (!ModelState.IsValid)
            {
                return View(vm);
            }

            var categoryInDb = await _categoryRepository.GetOneAsync(c => c.Id == vm.Id);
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
            var category = await _categoryRepository.GetOneAsync(c => c.Id == id);
            if (category == null)
            {
                TempData["Error"] = "Category Not Found";
                return RedirectToAction(nameof(Index));
            }

            _categoryRepository.Remove(category);
            await _categoryRepository.CommitAsync();

            TempData["Successful"] = "Category Deleted Successfully";
            return RedirectToAction(nameof(Index));
        }
    }
}
