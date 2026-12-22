using GymHub.ViewModel.GymAdmin;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GymHub.Areas.GymAdmin.Controllers
{
    [Area(CD.GYMADMIN_AREA)]
    [Authorize(Roles = CD.GYM_ADMIN)]
    public class ProductController : Controller
    {
        private readonly IRepository<Product> _productRepository;
        private readonly IRepository<Category> _categoryRepository;
        private readonly IRepository<Brand> _brandRepository;
        private readonly IRepository<Gym> _gymRepository;
        private readonly UserManager<ApplicationUser> _userManager;

        public ProductController(
            IRepository<Product> productRepository,
            IRepository<Category> categoryRepository,
            IRepository<Brand> brandRepository,
            IRepository<Gym> gymRepository,
            UserManager<ApplicationUser> userManager)
        {
            _productRepository = productRepository;
            _categoryRepository = categoryRepository;
            _brandRepository = brandRepository;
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

        private async Task LoadDropdownsAsync(ProductVM productVM)
        {
            var categories = await _categoryRepository.GetListAsync(c => c.Status);
            var brands = await _brandRepository.GetListAsync(b => b.Status);

            productVM.Categories = categories.Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.Title,
                Selected = c.Id == productVM.CategoryId
            }).ToList();

            productVM.Brands = brands.Select(b => new SelectListItem
            {
                Value = b.Id.ToString(),
                Text = b.Name,
                Selected = b.Id == productVM.BrandId
            }).ToList();
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return View(new List<ProductVM>());
            }

            var products = await _productRepository.GetListAsync(
                p => p.GymId == gym.Id,
                includes: [p => p.Category, p => p.Brand]);

            var productVM = products.Select(p => new ProductVM
            {
                Id = p.Id,
                Name = p.Name,
                Description = p.Description,
                Price = p.Price,
                Stock = p.Stock,
                MainImage = p.MainImage,
                Status = p.Status,
                CategoryId = p.CategoryId,
                CategoryName = p.Category != null ? p.Category.Title : "Not Found",
                BrandId = p.BrandId,
                BrandName = p.Brand != null ? p.Brand.Name : "Not Found"
            }).ToList();

            return View(productVM);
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

            var productVM = new ProductVM();
            await LoadDropdownsAsync(productVM);
            return View(productVM);
        }

        [HttpPost]
        public async Task<IActionResult> Create(ProductVM productVM)
        {
            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return RedirectToAction(nameof(Index));
            }

            if (!await _categoryRepository.AnyAsync(c => c.Id == productVM.CategoryId))
                ModelState.AddModelError("CategoryId", "Please select an existing Category.");

            if (!await _brandRepository.AnyAsync(b => b.Id == productVM.BrandId))
                ModelState.AddModelError("BrandId", "Please select an existing Brand.");

            if (!ModelState.IsValid)
            {
                await LoadDropdownsAsync(productVM);
                return View(productVM);
            }

            string imageName = "Default.png";

            if (productVM.ImageFile != null && productVM.ImageFile.Length > 0)
            {
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "GymAdmin", "Images", "Product");
                Directory.CreateDirectory(uploadsFolder);

                imageName = $"{Guid.NewGuid()}{Path.GetExtension(productVM.ImageFile.FileName)}";
                var imagePath = Path.Combine(uploadsFolder, imageName);

                await using var fileStream = new FileStream(imagePath, FileMode.Create);
                await productVM.ImageFile.CopyToAsync(fileStream);
            }

            var product = new Product
            {
                Name = productVM.Name,
                Description = productVM.Description,
                Price = productVM.Price,
                Stock = productVM.Stock,
                MainImage = imageName,
                Status = productVM.Status,
                CategoryId = productVM.CategoryId,
                BrandId = productVM.BrandId,
                GymId = gym.Id
            };

            await _productRepository.AddAsync(product);
            await _productRepository.CommitAsync();

            TempData["Successful"] = "Product Created Successfully";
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

            var product = await _productRepository.GetOneAsync(p => p.Id == id && p.GymId == gym.Id);
            if (product == null)
            {
                TempData["Error"] = "Product Not Found";
                return RedirectToAction(nameof(Index));
            }

            var productVM = new ProductVM
            {
                Id = product.Id,
                Name = product.Name,
                Description = product.Description,
                Price = product.Price,
                Stock = product.Stock,
                MainImage = product.MainImage,
                Status = product.Status,
                CategoryId = product.CategoryId,
                BrandId = product.BrandId
            };

            await LoadDropdownsAsync(productVM);
            return View(productVM);
        }

        [HttpPost]
        public async Task<IActionResult> Update(ProductVM productVM)
        {
            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return RedirectToAction(nameof(Index));
            }

            if (!await _categoryRepository.AnyAsync(c => c.Id == productVM.CategoryId))
                ModelState.AddModelError("CategoryId", "Please select an existing Category.");

            if (!await _brandRepository.AnyAsync(b => b.Id == productVM.BrandId))
                ModelState.AddModelError("BrandId", "Please select an existing Brand.");

            if (!ModelState.IsValid)
            {
                await LoadDropdownsAsync(productVM);
                return View(productVM);
            }

            var product = await _productRepository.GetOneAsync(p => p.Id == productVM.Id && p.GymId == gym.Id);
            if (product == null)
            {
                TempData["Error"] = "Product Not Found";
                return RedirectToAction(nameof(Index));
            }

            product.Name = productVM.Name;
            product.Description = productVM.Description;
            product.Price = productVM.Price;
            product.Stock = productVM.Stock;
            product.Status = productVM.Status;
            product.CategoryId = productVM.CategoryId;
            product.BrandId = productVM.BrandId;

            string? newImageName = null;
            string? oldImageName = product.MainImage;

            if (productVM.ImageFile != null && productVM.ImageFile.Length > 0)
            {
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "GymAdmin", "Images", "Product");
                Directory.CreateDirectory(uploadsFolder);

                newImageName = $"{Guid.NewGuid()}{Path.GetExtension(productVM.ImageFile.FileName)}";
                var imagePath = Path.Combine(uploadsFolder, newImageName);

                await using var fileStream = new FileStream(imagePath, FileMode.Create);
                await productVM.ImageFile.CopyToAsync(fileStream);

                product.MainImage = newImageName;
            }

            _productRepository.Update(product);
            await _productRepository.CommitAsync();

            if (newImageName != null && !string.IsNullOrEmpty(oldImageName) && !oldImageName.Equals("Default.png", StringComparison.OrdinalIgnoreCase))
            {
                var oldImagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "GymAdmin", "Images", "Product", Path.GetFileName(oldImageName));
                if (System.IO.File.Exists(oldImagePath))
                {
                    System.IO.File.Delete(oldImagePath);
                }
            }

            TempData["Successful"] = "Product Updated Successfully";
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

            var product = await _productRepository.GetOneAsync(p => p.Id == id && p.GymId == gym.Id);
            if (product == null)
            {
                TempData["Error"] = "Product Not Found";
                return RedirectToAction(nameof(Index));
            }

            var imageName = product.MainImage;

            try
            {
                _productRepository.Remove(product);
                await _productRepository.CommitAsync();
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "Cannot delete this Product because it has related records.";
                return RedirectToAction(nameof(Index));
            }

            if (!string.IsNullOrEmpty(imageName) && !imageName.Equals("Default.png", StringComparison.OrdinalIgnoreCase))
            {
                var imagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "GymAdmin", "Images", "Product", Path.GetFileName(imageName));
                if (System.IO.File.Exists(imagePath))
                {
                    System.IO.File.Delete(imagePath);
                }
            }

            TempData["Successful"] = "Product Deleted Successfully";
            return RedirectToAction(nameof(Index));
        }
    }
}