
using GymHub.Data;
using GymHub.Repositories;
using GymHub.ViewModel;
//using GymHub.ViewModel;
using Microsoft.AspNetCore.Mvc;

namespace GymHub.Areas.GymAdmin.Controllers
{
    [Area(CD.GYM_ADMIN)]
    public class SectionController : Controller
    {
        private readonly IRepository<Section> _sectionRepository;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly IRepository<Gym> _gymRepository;

        public SectionController(
            IRepository<Section> sectionRepository,
            IRepository<Gym> gymRepository,
            IWebHostEnvironment webHostEnvironment)
        {
            _sectionRepository = sectionRepository;
            _gymRepository = gymRepository;
            _webHostEnvironment = webHostEnvironment;
        }

        // GET: All Sections
        public async Task<IActionResult> Index()
        {
            var sections = await _sectionRepository.GetListAsync();

            var sectionVM = sections.Select(s => new SectionVM
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                MainImage = s.MainImage,
                GymId = s.GymId
            }).ToList();

            return View(sectionVM);
        }

        // GET: Create Section
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        // POST: Create Section
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SectionVM sectionVM)
        {
            if (!ModelState.IsValid)
            {
                return View(sectionVM);
            }

            // Check if Gym exists
            var gymExists = await _gymRepository.AnyAsync(
                g => g.Id == sectionVM.GymId
            );

            if (!gymExists)
            {
                ModelState.AddModelError(
                    "GymId",
                    "Please select an existing Gym."
                );

                return View(sectionVM);
            }

            string? imageName = null;

            // Upload Image
            if (sectionVM.ImageFile != null &&
                sectionVM.ImageFile.Length > 0)
            {
                var uploadsFolder = Path.Combine(
                    _webHostEnvironment.WebRootPath,
                    "images",
                    "sections"
                );

                Directory.CreateDirectory(uploadsFolder);

                imageName = $"{Guid.NewGuid()}{Path.GetExtension(sectionVM.ImageFile.FileName)}";

                var imagePath = Path.Combine(
                    uploadsFolder,
                    imageName
                );

                using (var fileStream = new FileStream(
                    imagePath,
                    FileMode.Create))
                {
                    await sectionVM.ImageFile.CopyToAsync(fileStream);
                }
            }

            // Convert ViewModel to Model
            var section = new Section
            {
                Name = sectionVM.Name,
                Description = sectionVM.Description,
                MainImage = imageName ?? "Default.png",
                GymId = sectionVM.GymId
            };

            await _sectionRepository.AddAsync(section);
            await _sectionRepository.CommitAsync();

            TempData["Successful"] = "Section Created Successfully";

            return RedirectToAction(nameof(Index));
        }
        [HttpGet]
        public async Task<IActionResult> Edit(int id)

        {
            var section = await _sectionRepository.GetOneAsync(s => s.Id == id);

            if (section == null)
            {
                return NotFound();
            }
            var sectionVM = new SectionVM
            {
                Id = section.Id,
                Name = section.Name,
                Description = section.Description,
                MainImage = section.MainImage,
                GymId = section.GymId
            };
            return View(sectionVM);
        }
        [HttpPost]
        public async Task<IActionResult> Edit(SectionVM sectionVM)
        {
            if (!ModelState.IsValid)
            {
                return View(sectionVM);
            }
            var section = await _sectionRepository.GetOneAsync(s => s.Id == sectionVM.Id);
            var gymExists = await _gymRepository.AnyAsync(g => g.Id == sectionVM.GymId);

            if (!gymExists)
            {
                ModelState.AddModelError(
                    "GymId",
                    "Please select an existing Gym."
                );

                return View(sectionVM);
            }
            section.Name = sectionVM.Name;
            section.Description = sectionVM.Description;
            section.GymId = sectionVM.GymId;

            if (sectionVM.ImageFile != null &&
                sectionVM.ImageFile.Length > 0)
            {
                var uploadsFolder = Path.Combine(
                    _webHostEnvironment.WebRootPath,
                    "images",
                    "sections"
                );

                Directory.CreateDirectory(uploadsFolder);

                var imageName =
                    $"{Guid.NewGuid()}{Path.GetExtension(sectionVM.ImageFile.FileName)}";

                var imagePath = Path.Combine(uploadsFolder, imageName);

                using (var fileStream = new FileStream(imagePath, FileMode.Create))
                {
                    await sectionVM.ImageFile.CopyToAsync(fileStream);
                }

                if (!string.IsNullOrEmpty(section.MainImage) &&
                    section.MainImage != "Default.png")
                {
                    var oldImagePath = Path.Combine(
                        uploadsFolder,
                        Path.GetFileName(section.MainImage)
                    );

                    if (System.IO.File.Exists(oldImagePath))
                    {
                        System.IO.File.Delete(oldImagePath);
                    }
                }

                section.MainImage = imageName;
            }

            _sectionRepository.Update(section);

            await _sectionRepository.CommitAsync();

            TempData["Successful"] = "Section Updated Successfully";

            return RedirectToAction(nameof(Index));



        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            // Get Section
            var section = await _sectionRepository.GetOneAsync(
                s => s.Id == id
            );

            if (section == null)
            {
                return NotFound();
            }

            // Save images name before deleting section
            var imageName = section.MainImage;

            // Delete Section from database
            _sectionRepository.Remove(section);

            await _sectionRepository.CommitAsync();

            // Delete image from wwwroot
            if (!string.IsNullOrEmpty(imageName) &&
                imageName != "Default.png")
            {
                var imagePath = Path.Combine(
                    _webHostEnvironment.WebRootPath,
                    "images",
                    "sections",
                    Path.GetFileName(imageName)
                );

                if (System.IO.File.Exists(imagePath))
                {
                    System.IO.File.Delete(imagePath);
                }
            }

            TempData["Successful"] = "Section Deleted Successfully";

            return RedirectToAction(nameof(Index));
        }

    }
}
