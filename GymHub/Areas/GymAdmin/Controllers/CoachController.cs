
using GymHub.Data;
using GymHub.Models;
using GymHub.Repositories;
using GymHub.ViewModel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GymHub.Areas.GymAdmin.Controllers
{
    [Area(CD.GYM_ADMIN)]
    public class CoachController : Controller
    {
        private readonly IRepository<Coach> _coachRepository;
        private readonly IRepository<Section> _sectionRepository;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public CoachController(
            IRepository<Coach> coachRepository,
            IRepository<Section> sectionRepository,
            IWebHostEnvironment webHostEnvironment)
        {
            _coachRepository = coachRepository;
            _sectionRepository = sectionRepository;
            _webHostEnvironment = webHostEnvironment;
        }

        // Load Sections Dropdown
        private async Task LoadSections(int? selectedSectionId = null)
        {
            var sections = await _sectionRepository.GetListAsync();

            ViewBag.Sections = new SelectList(
                sections,
                "Id",
                "Name",
                selectedSectionId
            );
        }

        // GET: All Coaches
        [HttpGet]
        
        public async Task<IActionResult> Index()
        {
            var coaches = await _coachRepository.GetListAsync(
                includes: new System.Linq.Expressions.Expression<Func<Coach, object>>[]
                {
            c => c.Section
                }
            );

            var coachVM = coaches.Select(c => new CoachVM
            {
                Id = c.Id,
                FName = c.FName,
                LName = c.LName,
                Bio = c.Bio,
                Price = c.Price,
                MainImage = c.MainImage,
                Status = c.Status,
                SectionId = c.SectionId,
                SectionName = c.Section != null ? c.Section.Name : "Not Found"
            }).ToList();

            return View(coachVM);
        }
        // GET: Create Coach
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadSections();

            return View();
        }

        // POST: Create Coach
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CoachVM coachVM)
        {
            if (coachVM.SectionId <= 0)
            {
                ModelState.AddModelError(
                    "SectionId",
                    "Please select a Section."
                );
            }

            var sectionExists = await _sectionRepository.AnyAsync(
                s => s.Id == coachVM.SectionId
            );

            if (!sectionExists)
            {
                ModelState.AddModelError(
                    "SectionId",
                    "Please select an existing Section."
                );
            }

            if (!ModelState.IsValid)
            {
                await LoadSections(coachVM.SectionId);
                return View(coachVM);
            }

            string imageName = "Default.png";

            // Upload Image
            if (coachVM.ImageFile != null &&
                coachVM.ImageFile.Length > 0)
            {
                var uploadsFolder = Path.Combine(
                    _webHostEnvironment.WebRootPath,
                    "images",
                    "coaches"
                );

                Directory.CreateDirectory(uploadsFolder);

                imageName = $"{Guid.NewGuid()}{Path.GetExtension(coachVM.ImageFile.FileName)}";

                var imagePath = Path.Combine(
                    uploadsFolder,
                    imageName
                );

                using (var fileStream = new FileStream(
                    imagePath,
                    FileMode.Create))
                {
                    await coachVM.ImageFile.CopyToAsync(fileStream);
                }
            }

            // Convert ViewModel to Model
            var coach = new Coach
            {
                FName = coachVM.FName,
                LName = coachVM.LName,
                Bio = coachVM.Bio,
                Price = coachVM.Price,
                MainImage = imageName,
                Status = coachVM.Status,
                SectionId = coachVM.SectionId
            };

            await _coachRepository.AddAsync(coach);
            await _coachRepository.CommitAsync();

            TempData["Successful"] = "Coach Created Successfully";

            return RedirectToAction(nameof(Index));
        }

        // GET: Edit Coach
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var coach = await _coachRepository.GetOneAsync(
                c => c.Id == id
            );

            if (coach == null)
            {
                return NotFound();
            }

            var coachVM = new CoachVM
            {
                Id = coach.Id,
                FName = coach.FName,
                LName = coach.LName,
                Bio = coach.Bio,
                Price = coach.Price,
                MainImage = coach.MainImage,
                Status = coach.Status,
                SectionId = coach.SectionId
            };

            await LoadSections(coach.SectionId);

            return View(coachVM);
        }

        // POST: Edit Coach
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(CoachVM coachVM)
        {
            if (coachVM.SectionId <= 0)
            {
                ModelState.AddModelError(
                    "SectionId",
                    "Please select a Section."
                );
            }

            var sectionExists = await _sectionRepository.AnyAsync(
                s => s.Id == coachVM.SectionId
            );

            if (!sectionExists)
            {
                ModelState.AddModelError(
                    "SectionId",
                    "Please select an existing Section."
                );
            }

            if (!ModelState.IsValid)
            {
                await LoadSections(coachVM.SectionId);
                return View(coachVM);
            }

            var coach = await _coachRepository.GetOneAsync(
                c => c.Id == coachVM.Id
            );

            if (coach == null)
            {
                return NotFound();
            }

            coach.FName = coachVM.FName;
            coach.LName = coachVM.LName;
            coach.Bio = coachVM.Bio;
            coach.Price = coachVM.Price;
            coach.Status = coachVM.Status;
            coach.SectionId = coachVM.SectionId;

            string? newImageName = null;
            string? oldImageName = coach.MainImage;

            // Upload New Image
            if (coachVM.ImageFile != null &&
                coachVM.ImageFile.Length > 0)
            {
                var uploadsFolder = Path.Combine(
                    _webHostEnvironment.WebRootPath,
                    "images",
                    "coaches"
                );

                Directory.CreateDirectory(uploadsFolder);

                newImageName = $"{Guid.NewGuid()}{Path.GetExtension(coachVM.ImageFile.FileName)}";

                var imagePath = Path.Combine(
                    uploadsFolder,
                    newImageName
                );

                using (var fileStream = new FileStream(
                    imagePath,
                    FileMode.Create))
                {
                    await coachVM.ImageFile.CopyToAsync(fileStream);
                }

                coach.MainImage = newImageName;
            }

            _coachRepository.Update(coach);
            await _coachRepository.CommitAsync();

            // Delete Old Image After Successful Update
            if (newImageName != null &&
                !string.IsNullOrEmpty(oldImageName) &&
                oldImageName != "Default.png")
            {
                var oldImagePath = Path.Combine(
                    _webHostEnvironment.WebRootPath,
                    "images",
                    "coaches",
                    Path.GetFileName(oldImageName)
                );

                if (System.IO.File.Exists(oldImagePath))
                {
                    System.IO.File.Delete(oldImagePath);
                }
            }

            TempData["Successful"] = "Coach Updated Successfully";

            return RedirectToAction(nameof(Index));
        }

        // POST: Delete Coach
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var coach = await _coachRepository.GetOneAsync(
                c => c.Id == id
            );

            if (coach == null)
            {
                return NotFound();
            }

            var imageName = coach.MainImage;

            try
            {
                _coachRepository.Remove(coach);

                await _coachRepository.CommitAsync();
            }
            catch (DbUpdateException)
            {
                TempData["Error"] =
                    "Cannot delete this Coach because it has related records.";

                return RedirectToAction(nameof(Index));
            }

            // Delete Image After Successful Database Deletion
            if (!string.IsNullOrEmpty(imageName) &&
                imageName != "Default.png")
            {
                var imagePath = Path.Combine(
                    _webHostEnvironment.WebRootPath,
                    "images",
                    "coaches",
                    Path.GetFileName(imageName)
                );

                if (System.IO.File.Exists(imagePath))
                {
                    System.IO.File.Delete(imagePath);
                }
            }

            TempData["Successful"] = "Coach Deleted Successfully";

            return RedirectToAction(nameof(Index));
        }
    }
}
