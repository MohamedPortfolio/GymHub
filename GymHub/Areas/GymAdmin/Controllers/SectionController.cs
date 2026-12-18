namespace GymHub.Areas.GymAdmin.Controllers
{
    [Area(CD.GYMADMIN_AREA)]
    [Authorize(Roles = CD.GYM_ADMIN)]
    public class SectionController : Controller
    {
        private readonly IRepository<Section> _sectionRepository;
        private readonly IRepository<Gym> _gymRepository;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public SectionController(
            IRepository<Section> sectionRepository,
            IRepository<Gym> gymRepository,
            IWebHostEnvironment webHostEnvironment)
        {
            _sectionRepository = sectionRepository;
            _gymRepository = gymRepository;
            _webHostEnvironment = webHostEnvironment;
        }

        [HttpGet]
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

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(SectionVM sectionVM)
        {
            if (!ModelState.IsValid)
            {
                return View(sectionVM);
            }

            if (!await _gymRepository.AnyAsync(g => g.Id == sectionVM.GymId))
            {
                ModelState.AddModelError("GymId", "Please select an existing Gym.");
                return View(sectionVM);
            }

            string imageName = "Default.png";

            if (sectionVM.ImageFile != null && sectionVM.ImageFile.Length > 0)
            {
                var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "images", "sections");
                Directory.CreateDirectory(uploadsFolder);

                imageName = $"{Guid.NewGuid()}{Path.GetExtension(sectionVM.ImageFile.FileName)}";
                var imagePath = Path.Combine(uploadsFolder, imageName);

                await using var fileStream = new FileStream(imagePath, FileMode.Create);
                await sectionVM.ImageFile.CopyToAsync(fileStream);
            }

            var section = new Section
            {
                Name = sectionVM.Name,
                Description = sectionVM.Description,
                MainImage = imageName,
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
                TempData["Error"] = "Section Not Found";
                return RedirectToAction(nameof(Index));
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
            if (section == null)
            {
                TempData["Error"] = "Section Not Found";
                return RedirectToAction(nameof(Index));
            }

            if (!await _gymRepository.AnyAsync(g => g.Id == sectionVM.GymId))
            {
                ModelState.AddModelError("GymId", "Please select an existing Gym.");
                return View(sectionVM);
            }

            section.Name = sectionVM.Name;
            section.Description = sectionVM.Description;
            section.GymId = sectionVM.GymId;

            string? newImageName = null;
            string? oldImageName = section.MainImage;

            if (sectionVM.ImageFile != null && sectionVM.ImageFile.Length > 0)
            {
                var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "images", "sections");
                Directory.CreateDirectory(uploadsFolder);

                newImageName = $"{Guid.NewGuid()}{Path.GetExtension(sectionVM.ImageFile.FileName)}";
                var imagePath = Path.Combine(uploadsFolder, newImageName);

                await using var fileStream = new FileStream(imagePath, FileMode.Create);
                await sectionVM.ImageFile.CopyToAsync(fileStream);

                section.MainImage = newImageName;
            }

            _sectionRepository.Update(section);
            await _sectionRepository.CommitAsync();

            if (newImageName != null && !string.IsNullOrEmpty(oldImageName) && oldImageName != "Default.png")
            {
                var oldImagePath = Path.Combine(_webHostEnvironment.WebRootPath, "images", "sections", Path.GetFileName(oldImageName));
                if (System.IO.File.Exists(oldImagePath))
                {
                    System.IO.File.Delete(oldImagePath);
                }
            }

            TempData["Successful"] = "Section Updated Successfully";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var section = await _sectionRepository.GetOneAsync(s => s.Id == id);
            if (section == null)
            {
                TempData["Error"] = "Section Not Found";
                return RedirectToAction(nameof(Index));
            }

            var imageName = section.MainImage;

            try
            {
                _sectionRepository.Remove(section);
                await _sectionRepository.CommitAsync();
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "Cannot delete this Section because it has related records.";
                return RedirectToAction(nameof(Index));
            }

            if (!string.IsNullOrEmpty(imageName) && imageName != "Default.png")
            {
                var imagePath = Path.Combine(_webHostEnvironment.WebRootPath, "images", "sections", Path.GetFileName(imageName));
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
