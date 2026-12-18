using GymHub.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymHub.Areas.SuperAdmin.Controllers
{
    [Area("SuperAdmin")]
    public class CategoryController : Controller
    {
        private readonly IRepository<Category> _categoryRepository;

        public CategoryController(IRepository<Category> categoryRepository)
        {
            _categoryRepository = categoryRepository;
        }

        public async Task<IActionResult> Index()
        {
            var categories = await _categoryRepository.GetListAsync();
            return View(categories.AsEnumerable());
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create( Category category )
        {
           await _categoryRepository.AddAsync(category);
           await _categoryRepository.CommitAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Update( int Id )
        {
            var category = await _categoryRepository.GetOneAsync(c=>c.Id == Id);

            if (category == null)
            {
                return NotFound();
            }
            return View(category);
        }

        [HttpPost]
        public async Task<IActionResult> Update(Category category)
        {
            _categoryRepository.Update(category);
            await _categoryRepository.CommitAsync();
            return RedirectToAction(nameof(Index)); 
        }

        public async Task<IActionResult> Delete(int Id)
        {
            var category = await _categoryRepository.GetOneAsync(c=>c.Id ==Id);

                  _categoryRepository.Remove(category);
            await _categoryRepository.CommitAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}
