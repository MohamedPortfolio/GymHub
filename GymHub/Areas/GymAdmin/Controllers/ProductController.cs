using GymHub.ViewModel.GymAdmin;
using GymHub.ViewModel.SuperAdmin;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GymHub.Areas.GymAdmin.Controllers
{
    [Area(CD.GYMADMIN_AREA)]
    [Authorize(Roles = CD.GYM_ADMIN)]
    public class ProductController : Controller
    {
        private const int DefaultPageSize = 10;

        private readonly IRepository<Product> _productRepository;
        private readonly IRepository<Category> _categoryRepository;
        private readonly IRepository<Brand> _brandRepository;
        private readonly IRepository<Gym> _gymRepository;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<ProductController> _logger;
        private readonly IWebHostEnvironment _environment;

        public ProductController(
            IRepository<Product> productRepository,
            IRepository<Category> categoryRepository,
            IRepository<Brand> brandRepository,
            IRepository<Gym> gymRepository,
            UserManager<ApplicationUser> userManager,
            ILogger<ProductController> logger,
            IWebHostEnvironment environment)
        {
            _productRepository = productRepository;
            _categoryRepository = categoryRepository;
            _brandRepository = brandRepository;
            _gymRepository = gymRepository;
            _userManager = userManager;
            _logger = logger;
            _environment = environment;
        }

        private string ProductImagesFolder =>
            Path.Combine(_environment.WebRootPath, "GymAdmin", "Images", "Product");

        private async Task<Gym?> GetCurrentGymAsync()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return null;

            return await _gymRepository.GetOneAsync(g => g.AdminUserId == userId);
        }

        private async Task LoadDropdownsAsync(ProductVM productVM, int gymId)
        {
            var categories = await _categoryRepository.GetListAsync(c => c.Status && c.GymId == gymId);
            var brands = await _brandRepository.GetListAsync(b => b.Status && b.GymId == gymId);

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
        public async Task<IActionResult> Index(int page = 1, int pageSize = DefaultPageSize)
        {
            if (page < 1) page = 1;
            if (pageSize < 5 || pageSize > 100) pageSize = DefaultPageSize;

            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return View(new PagedResult<ProductVM> { Page = page, PageSize = pageSize });
            }

            var query = _productRepository.Query(isTracked: false)
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .Where(p => p.GymId == gym.Id)
                .OrderBy(p => p.Id);

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            if (totalPages > 0 && page > totalPages) page = totalPages;

            var products = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var items = products.Select(p => new ProductVM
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

            ViewBag.Pager = new PagerVM
            {
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                Area = CD.GYMADMIN_AREA,
                Controller = "Product",
                Action = "Index"
            };

            return View(new PagedResult<ProductVM>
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

            var productVM = new ProductVM();
            await LoadDropdownsAsync(productVM, gym.Id);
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

            if (!await _categoryRepository.AnyAsync(c => c.Id == productVM.CategoryId && c.GymId == gym.Id))
                ModelState.AddModelError("CategoryId", "Please select a category that belongs to your gym.");

            if (!await _brandRepository.AnyAsync(b => b.Id == productVM.BrandId && b.GymId == gym.Id))
                ModelState.AddModelError("BrandId", "Please select a brand that belongs to your gym.");

            if (!ImageUploadHelper.TryValidate(productVM.ImageFile, out var imageError))
                ModelState.AddModelError(nameof(productVM.ImageFile), imageError);

            if (!ModelState.IsValid)
            {
                await LoadDropdownsAsync(productVM, gym.Id);
                return View(productVM);
            }

            string imageName = ImageUploadHelper.DefaultImageName;
            string? savedImageName = null;

            if (productVM.ImageFile is not null && productVM.ImageFile.Length > 0)
            {
                try
                {
                    savedImageName = await ImageUploadHelper.SaveAsync(productVM.ImageFile, ProductImagesFolder);
                    imageName = savedImageName;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to save product image.");
                    ModelState.AddModelError(nameof(productVM.ImageFile), "Unable to save the uploaded image. Please try again.");
                    await LoadDropdownsAsync(productVM, gym.Id);
                    return View(productVM);
                }
            }

            var product = new Product
            {
                Name = productVM.Name,
                Description = productVM.Description ?? string.Empty,
                Price = productVM.Price,
                Stock = productVM.Stock,
                MainImage = imageName,
                Status = productVM.Status,
                CategoryId = productVM.CategoryId,
                BrandId = productVM.BrandId,
                GymId = gym.Id
            };

            try
            {
                await _productRepository.AddAsync(product);
                await _productRepository.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create product.");
                ImageUploadHelper.Delete(ProductImagesFolder, savedImageName);
                ModelState.AddModelError(string.Empty, "Failed to create product. Please try again.");
                await LoadDropdownsAsync(productVM, gym.Id);
                return View(productVM);
            }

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

            await LoadDropdownsAsync(productVM, gym.Id);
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

            if (!await _categoryRepository.AnyAsync(c => c.Id == productVM.CategoryId && c.GymId == gym.Id))
                ModelState.AddModelError("CategoryId", "Please select a category that belongs to your gym.");

            if (!await _brandRepository.AnyAsync(b => b.Id == productVM.BrandId && b.GymId == gym.Id))
                ModelState.AddModelError("BrandId", "Please select a brand that belongs to your gym.");

            if (!ImageUploadHelper.TryValidate(productVM.ImageFile, out var imageError))
                ModelState.AddModelError(nameof(productVM.ImageFile), imageError);

            if (!ModelState.IsValid)
            {
                await LoadDropdownsAsync(productVM, gym.Id);
                return View(productVM);
            }

            var product = await _productRepository.GetOneAsync(p => p.Id == productVM.Id && p.GymId == gym.Id);
            if (product == null)
            {
                TempData["Error"] = "Product Not Found";
                return RedirectToAction(nameof(Index));
            }

            product.Name = productVM.Name;
            product.Description = productVM.Description ?? string.Empty;
            product.Price = productVM.Price;
            product.Stock = productVM.Stock;
            product.Status = productVM.Status;
            product.CategoryId = productVM.CategoryId;
            product.BrandId = productVM.BrandId;

            string? newImageName = null;
            string? oldImageName = product.MainImage;

            if (productVM.ImageFile is not null && productVM.ImageFile.Length > 0)
            {
                try
                {
                    newImageName = await ImageUploadHelper.SaveAsync(productVM.ImageFile, ProductImagesFolder);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to save product image for product {ProductId}.", productVM.Id);
                    ModelState.AddModelError(nameof(productVM.ImageFile), "Unable to save the uploaded image. Please try again.");
                    await LoadDropdownsAsync(productVM, gym.Id);
                    return View(productVM);
                }

                product.MainImage = newImageName;
            }

            try
            {
                _productRepository.Update(product);
                await _productRepository.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update product {ProductId}.", productVM.Id);
                ImageUploadHelper.Delete(ProductImagesFolder, newImageName);
                ModelState.AddModelError(string.Empty, "Failed to update product. Please try again.");
                await LoadDropdownsAsync(productVM, gym.Id);
                return View(productVM);
            }

            if (newImageName != null)
            {
                ImageUploadHelper.Delete(ProductImagesFolder, oldImageName);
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

            ImageUploadHelper.Delete(ProductImagesFolder, imageName);

            TempData["Successful"] = "Product Deleted Successfully";
            return RedirectToAction(nameof(Index));
        }
    }
}
