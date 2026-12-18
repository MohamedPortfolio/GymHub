
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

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
        public async Task<IActionResult> Index(int pageNumber = 1)
        {
            int pageSize = 5;
            var brands = await _brandRepository.GetListAsync();

            int totalItems = brands.Count();
            var pagedBrands = brands
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.CurrentPage = pageNumber;
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalItems / pageSize);

            return View(pagedBrands);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(Brand brand, IFormFile? ImageFile)
        {
            if (!ModelState.IsValid)
            {
                return View(brand);
            }

            if (ImageFile != null && ImageFile.Length > 0)
            {
                var imagesFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images");
                Directory.CreateDirectory(imagesFolder);

                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(ImageFile.FileName)}";
                var filePath = Path.Combine(imagesFolder, fileName);

                await using var stream = System.IO.File.Create(filePath);
                await ImageFile.CopyToAsync(stream);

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
            var brand = await _brandRepository.GetOneAsync(g => g.Id == id);
            if (brand == null)
            {
                TempData["Error"] = "Brand Not Found";
                return RedirectToAction(nameof(Index));
            }

            return View(brand);
        }

        [HttpPost]
        public async Task<IActionResult> Update(Brand brand, IFormFile? ImageFile)
        {
            if (!ModelState.IsValid)
            {
                return View(brand);
            }

            var brandInDb = await _brandRepository.GetOneAsync(g => g.Id == brand.Id, isTracked: false);
            if (brandInDb == null)
            {
                TempData["Error"] = "Brand Not Found";
                return RedirectToAction(nameof(Index));
            }

            if (ImageFile != null && ImageFile.Length > 0)
            {
                var imagesFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images");
                Directory.CreateDirectory(imagesFolder);

                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(ImageFile.FileName)}";
                var filePath = Path.Combine(imagesFolder, fileName);

                await using var stream = System.IO.File.Create(filePath);
                await ImageFile.CopyToAsync(stream);

                if (!string.IsNullOrEmpty(brandInDb.MainImage))
                {
                    var oldFilePath = Path.Combine(imagesFolder, brandInDb.MainImage);
                    if (System.IO.File.Exists(oldFilePath))
                    {
                        System.IO.File.Delete(oldFilePath);
                    }
                }

                brand.MainImage = fileName;
            }
            else
            {
                brand.MainImage = brandInDb.MainImage;
            }

            _brandRepository.Update(brand);
            await _brandRepository.CommitAsync();

            TempData["Successful"] = "Brand Updated Successfully";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var brand = await _brandRepository.GetOneAsync(c => c.Id == id);
            if (brand == null)
            {
                TempData["Error"] = "Brand Not Found";
                return RedirectToAction(nameof(Index));
            }

            if (!string.IsNullOrEmpty(brand.MainImage))
            {
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", brand.MainImage);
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
