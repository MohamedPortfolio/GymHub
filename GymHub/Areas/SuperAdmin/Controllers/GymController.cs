using GymHub.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace GymHub.Areas.SuperAdmin.Controllers
{
    [Area("SuperAdmin")]
    public class GymController : Controller
    {
        private readonly IRepository<Gym> _GymRepository;

        public GymController(IRepository<Gym> gymRepository)
        {
            _GymRepository = gymRepository;
        }

        public async Task<IActionResult> Index(int pageNumber = 1 )
        {
            int pageSize = 2; // عدد العناصر في كل صفحة (ممكن تغيرها براحتك)
            ///var actors = _Context.Actors.AsQueryable();
            var actors = await _GymRepository.GetListAsync();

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

        public async Task<IActionResult> Create(Gym gym, IFormFile ImageFile) // الشرح تحت 
        {
            if (ImageFile != null && ImageFile.Length > 0)
            {
                var fileName = Guid.NewGuid().ToString() + "-" + ImageFile.FileName;

                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", fileName);

                using (var Stream = System.IO.File.Create(filePath))
                {
                    ImageFile.CopyTo(Stream);
                }

                gym.MainImage = fileName;

            }
            ///_Context.Actors.Add(actor);
            ///_Context.SaveChanges();
            await _GymRepository.AddAsync(gym);
            await _GymRepository.CommitAsync();

            return RedirectToAction(nameof(Index));
        }



        [HttpGet]
        public async Task<IActionResult> Update(int Id)
        {
            var gym = await _GymRepository.GetOneAsync(g=>g.Id == Id);
            
            if(gym == null)
            {
                return NotFound();
            }
            return View(gym);
        }

        [HttpPost]
        public async Task<IActionResult> Update( Gym gym , IFormFile ImageFile )
        {
            var GymInDb = await _GymRepository.GetOneAsync(g=>g.Id == gym.Id , isTracked: false );

            if (ImageFile != null && ImageFile.Length > 0)
            {
                var fileName = Guid.NewGuid() + "-" + ImageFile.FileName;
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", fileName);

                using (var Steam = System.IO.File.Create(filePath))//
                {
                    ImageFile.CopyTo(Steam);
                }

                gym.MainImage = fileName;// بعدل الاسم في الداتا بيز

                // دي عشان لما اخد فايل او صوره جديده يمسح القديم عشان المساحه
                var oldFilePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", GymInDb.MainImage);

                if (System.IO.File.Exists(oldFilePath))
                {
                    System.IO.File.Delete(oldFilePath);
                }
            }

            else
            {
                gym.MainImage = GymInDb.MainImage;
            }
                  _GymRepository.Update(gym);
            await _GymRepository.CommitAsync();
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int Id)
        {
            var gym = await _GymRepository.GetOneAsync(c => c.Id == Id);

            // دي عشان لما اخد فايل او صوره جديده يمسح القديم عشان المساحه
            var FilePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", gym.MainImage);

            if (System.IO.File.Exists(FilePath))
            {
                System.IO.File.Delete(FilePath);
            }

            
                  _GymRepository.Remove(gym);
            await _GymRepository.CommitAsync();

            return RedirectToAction(nameof(Index));
        }


    }
}
