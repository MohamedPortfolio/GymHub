using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymHub.Areas.SuperAdmin.Controllers
{
    [Area(CD.SUPERADMIN_AREA)]
    [Authorize(Roles = CD.SUPER_ADMIN)]
    public class GymController : Controller
    {
        private readonly IRepository<Gym> _gymRepository;

        public GymController(IRepository<Gym> gymRepository)
        {
            _gymRepository = gymRepository;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int pageNumber = 1)
        {
            int pageSize = 5;
            var gyms = await _gymRepository.GetListAsync();

            int totalItems = gyms.Count();
            var pagedGyms = gyms
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.CurrentPage = pageNumber;
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalItems / pageSize);

            return View(pagedGyms);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(Gym gym, IFormFile? ImageFile)
        {
            if (!ModelState.IsValid)
            {
                return View(gym);
            }

            if (ImageFile != null && ImageFile.Length > 0)
            {
                var imagesFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images");
                Directory.CreateDirectory(imagesFolder);

                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(ImageFile.FileName)}";
                var filePath = Path.Combine(imagesFolder, fileName);

                await using var stream = System.IO.File.Create(filePath);
                await ImageFile.CopyToAsync(stream);

                gym.MainImage = fileName;
            }

            await _gymRepository.AddAsync(gym);
            await _gymRepository.CommitAsync();

            TempData["Successful"] = "Gym Created Successfully";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Update(int id)
        {
            var gym = await _gymRepository.GetOneAsync(g => g.Id == id);
            if (gym == null)
            {
                TempData["Error"] = "Gym Not Found";
                return RedirectToAction(nameof(Index));
            }

            return View(gym);
        }

        [HttpPost]
        public async Task<IActionResult> Update(Gym gym, IFormFile? ImageFile)
        {
            if (!ModelState.IsValid)
            {
                return View(gym);
            }

            var gymInDb = await _gymRepository.GetOneAsync(g => g.Id == gym.Id, isTracked: false);
            if (gymInDb == null)
            {
                TempData["Error"] = "Gym Not Found";
                return RedirectToAction(nameof(Index));
            }

            gym.AdminUserId = gymInDb.AdminUserId;

            if (ImageFile != null && ImageFile.Length > 0)
            {
                var imagesFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images");
                Directory.CreateDirectory(imagesFolder);

                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(ImageFile.FileName)}";
                var filePath = Path.Combine(imagesFolder, fileName);

                await using var stream = System.IO.File.Create(filePath);
                await ImageFile.CopyToAsync(stream);

                if (!string.IsNullOrEmpty(gymInDb.MainImage))
                {
                    var oldFilePath = Path.Combine(imagesFolder, gymInDb.MainImage);
                    if (System.IO.File.Exists(oldFilePath))
                    {
                        System.IO.File.Delete(oldFilePath);
                    }
                }

                gym.MainImage = fileName;
            }
            else
            {
                gym.MainImage = gymInDb.MainImage;
            }

            _gymRepository.Update(gym);
            await _gymRepository.CommitAsync();

            TempData["Successful"] = "Gym Updated Successfully";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var gym = await _gymRepository.GetOneAsync(g => g.Id == id);
            if (gym == null)
            {
                TempData["Error"] = "Gym Not Found";
                return RedirectToAction(nameof(Index));
            }

            if (!string.IsNullOrEmpty(gym.MainImage))
            {
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", gym.MainImage);
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }
            }

            _gymRepository.Remove(gym);
            await _gymRepository.CommitAsync();

            TempData["Successful"] = "Gym Deleted Successfully";
            return RedirectToAction(nameof(Index));
        }
    }
}
