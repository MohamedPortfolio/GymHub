using GymHub.ViewModel.SuperAdmin;

namespace GymHub.Areas.SuperAdmin.Controllers
{
    [Area(CD.SUPERADMIN_AREA)]
    [Authorize(Roles = CD.SUPER_ADMIN)]
    public class BrandController : Controller
    {
        private readonly IRepository<Brand> _brandRepository;

        public BrandController(IRepository<Brand> brandRepository)
        {
            _brandRepository = brandRepository;
        }

        [HttpGet]
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var brands = await _brandRepository.GetListAsync();
            var brandsVM = brands.Select(b => new BrandVM
            {
                Id = b.Id,
                Name = b.Name,
                MainImage = b.MainImage,
                Status = b.Status
            }).ToList();

            return View(brandsVM);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new BrandVM());
        }

        [HttpPost]
        public async Task<IActionResult> Create(BrandVM brandVM)
        {
            if (!ModelState.IsValid)
            {
                return View(brandVM);
            }

            var brand = new Brand
            {
                Name = brandVM.Name,
                Status = brandVM.Status
            };

            if (brandVM.ImageFile != null && brandVM.ImageFile.Length > 0)
            {
                var imagesFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Admin", "images","Brand");
                Directory.CreateDirectory(imagesFolder);

                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(brandVM.ImageFile.FileName)}";
                var filePath = Path.Combine(imagesFolder, fileName);

                await using var stream = System.IO.File.Create(filePath);
                await brandVM.ImageFile.CopyToAsync(stream);

                brand.MainImage = fileName;
            }

            await _brandRepository.AddAsync(brand);
            await _brandRepository.CommitAsync();

            TempData["Successful"] = "Brand Created Successfully";
            return RedirectToAction(nameof(Index));
        }
        [HttpGet]
        public async Task<IActionResult> Update(int id)
        {
            var brand = await _brandRepository.GetOneAsync(b => b.Id == id);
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
            if (!ModelState.IsValid)
            {
                return View(brandVM);
            }

            var brandInDb = await _brandRepository.GetOneAsync(b => b.Id == brandVM.Id);
            if (brandInDb == null)
            {
                TempData["Error"] = "Brand Not Found";
                return RedirectToAction(nameof(Index));
            }

            brandInDb.Name = brandVM.Name;
            brandInDb.Status = brandVM.Status;

            if (brandVM.ImageFile != null && brandVM.ImageFile.Length > 0)
            {
                var imagesFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Admin", "images", "Brand");
                Directory.CreateDirectory(imagesFolder);

                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(brandVM.ImageFile.FileName)}";
                var filePath = Path.Combine(imagesFolder, fileName);

                await using var stream = System.IO.File.Create(filePath);
                await brandVM.ImageFile.CopyToAsync(stream);

                if (!string.IsNullOrEmpty(brandInDb.MainImage))
                {
                    var oldFilePath = Path.Combine(imagesFolder, brandInDb.MainImage);
                    if (System.IO.File.Exists(oldFilePath))
                    {
                        System.IO.File.Delete(oldFilePath);
                    }
                }

                brandInDb.MainImage = fileName;
            }

            _brandRepository.Update(brandInDb);
            await _brandRepository.CommitAsync();

            TempData["Successful"] = "Brand Updated Successfully";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var brand = await _brandRepository.GetOneAsync(b => b.Id == id);
            if (brand == null)
            {
                TempData["Error"] = "Brand Not Found";
                return RedirectToAction(nameof(Index));
            }

            if (!string.IsNullOrEmpty(brand.MainImage))
            {
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Admin", "images", "Brand", brand.MainImage);
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }
            }

            _brandRepository.Remove(brand);
            await _brandRepository.CommitAsync();

            TempData["Successful"] = "Brand Deleted Successfully";
            return RedirectToAction(nameof(Index));
        }
    }
}
