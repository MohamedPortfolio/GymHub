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
            return View(categories);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(Category category)
        {
            if (!ModelState.IsValid)
            {
                return View(category);
            }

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

            return View(category);
        }

        [HttpPost]
        public async Task<IActionResult> Update(Category category)
        {
            if (!ModelState.IsValid)
            {
                return View(category);
            }

            _categoryRepository.Update(category);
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
