using GymHub.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace BrandHub.Areas.SuperAdmin.Controllers
{
    [Area("SuperAdmin")]
    public class BrandController : Controller
    {
        private readonly IRepository<Brand> _BrandRepository;

        public BrandController(IRepository<Brand> brandRepository)
        {
            _BrandRepository = brandRepository;
        }

        public async Task<IActionResult> Index(int pageNumber = 1)
        {
            int pageSize = 5; // عدد العناصر في كل صفحة (ممكن تغيرها براحتك)
            ///var actors = _Context.Actors.AsQueryable();
            var actors = await _BrandRepository.GetListAsync();

            // 1. لو في بحث بالتاريخ


            // حساب إجمالي عدد العناصر عشان نعرف هنعمل كم صفحة (لو احتجناها)
            int totalItems = actors.Count();

            // 2. تطبيق الـ Pagination (تقسيم الصفحات)
            var pagedActors = actors
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .AsEnumerable();

            // بنبعت رقم الصفحة الحالية وإجمالي الصفحات للـ View عشان أزرار التنقل
            ViewBag.CurrentPage = pageNumber;
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalItems / pageSize);

            return View(pagedActors);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(Brand brand, IFormFile ImageFile) // الشرح تحت 
        {
            if (ImageFile != null && ImageFile.Length > 0)
            {
                var fileName = Guid.NewGuid().ToString() + "-" + ImageFile.FileName;

                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", fileName);

                using (var Stream = System.IO.File.Create(filePath))
                {
                    ImageFile.CopyTo(Stream);
                }

                brand.MainImage = fileName;

            }
            ///_Context.Actors.Add(actor);
            ///_Context.SaveChanges();
            await _BrandRepository.AddAsync(brand);
            await _BrandRepository.CommitAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Update(int Id)
        {
            var brand = await _BrandRepository.GetOneAsync(g => g.Id == Id);

            if (brand == null)
            {
                return NotFound();
            }
            return View(brand);
        }

        [HttpPost]
        public async Task<IActionResult> Update(Brand brand, IFormFile ImageFile)
        {
            var BrandInDb = await _BrandRepository.GetOneAsync(g => g.Id == brand.Id , isTracked:false );

            if (ImageFile != null && ImageFile.Length > 0)
            {
                var fileName = Guid.NewGuid() + "-" + ImageFile.FileName;
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", fileName);

                using (var Steam = System.IO.File.Create(filePath))//
                {
                    ImageFile.CopyTo(Steam);
                }

                brand.MainImage = fileName;// بعدل الاسم في الداتا بيز

                // دي عشان لما اخد فايل او صوره جديده يمسح القديم عشان المساحه
                var oldFilePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", BrandInDb.MainImage);

                if (System.IO.File.Exists(oldFilePath))
                {
                    System.IO.File.Delete(oldFilePath);
                }
            }

            else
            {
                brand.MainImage = BrandInDb.MainImage;
            }
            _BrandRepository.Update(brand);
            await _BrandRepository.CommitAsync();
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int Id)
        {
            var brand = await _BrandRepository.GetOneAsync(c => c.Id == Id);

            // دي عشان لما اخد فايل او صوره جديده يمسح القديم عشان المساحه
            var FilePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", brand.MainImage);

            if (System.IO.File.Exists(FilePath))
            {
                System.IO.File.Delete(FilePath);
            }


            _BrandRepository.Remove(brand);
            await _BrandRepository.CommitAsync();

            return RedirectToAction(nameof(Index));
        }

    }
}
      

