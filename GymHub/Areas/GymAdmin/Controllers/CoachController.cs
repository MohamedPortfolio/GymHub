using GymHub.ViewModel.GymAdmin;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GymHub.Areas.GymAdmin.Controllers
{
    [Area(CD.GYMADMIN_AREA)]
    [Authorize(Roles = CD.GYM_ADMIN)]
    public class CoachController : Controller
    {
        private readonly IRepository<Coach> _coachRepository;
        private readonly IRepository<Section> _sectionRepository;
        private readonly IRepository<Gym> _gymRepository;
        private readonly UserManager<ApplicationUser> _userManager;

        public CoachController(
            IRepository<Coach> coachRepository,
            IRepository<Section> sectionRepository,
            IRepository<Gym> gymRepository,
            UserManager<ApplicationUser> userManager)
        {
            _coachRepository = coachRepository;
            _sectionRepository = sectionRepository;
            _gymRepository = gymRepository;
            _userManager = userManager;
        }

        //الميثورد اللي بتجيب الجيم للجيم ادمن 
        private async Task<Gym?> GetCurrentGymAsync()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return null;

            return await _gymRepository.GetOneAsync(g => g.AdminUserId == userId);
        }

        //الميثورد اللي بتجيب السيكشن للجيم ادمن 
        private async Task<List<SelectListItem>> GetSectionsAsync(int gymId, int? selectedSectionId = null)
        {
            var sections = await _sectionRepository.GetListAsync(s => s.GymId == gymId);
            return sections.Select(s => new SelectListItem
            {
                Value = s.Id.ToString(),
                Text = s.Name,
                Selected = selectedSectionId.HasValue && s.Id == selectedSectionId.Value
            }).ToList();
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return View(new List<CoachVM>());
            }

            var coaches = await _coachRepository.GetListAsync(
                c => c.Section.GymId == gym.Id,
                includes: [c => c.Section]);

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

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return RedirectToAction(nameof(Index));
            }

            var coachVM = new CoachVM
            {
                Sections = await GetSectionsAsync(gym.Id)
            };

            return View(coachVM);
        }

        [HttpPost]
        public async Task<IActionResult> Create(CoachVM coachVM)
        {
            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return RedirectToAction(nameof(Index));
            }

            if (coachVM.SectionId <= 0 || !await _sectionRepository.AnyAsync(s => s.Id == coachVM.SectionId && s.GymId == gym.Id))
            {
                ModelState.AddModelError("SectionId", "Please select an existing Section.");
            }

            if (!ModelState.IsValid)
            {
                coachVM.Sections = await GetSectionsAsync(gym.Id, coachVM.SectionId);
                return View(coachVM);
            }

            string imageName = "Default.png";

            if (coachVM.ImageFile != null && coachVM.ImageFile.Length > 0)
            {
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "GymAdmin", "Images", "Coach");
                Directory.CreateDirectory(uploadsFolder);

                imageName = $"{Guid.NewGuid()}{Path.GetExtension(coachVM.ImageFile.FileName)}";
                var imagePath = Path.Combine(uploadsFolder, imageName);

                await using var fileStream = new FileStream(imagePath, FileMode.Create);
                await coachVM.ImageFile.CopyToAsync(fileStream);
            }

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

        [HttpGet]
        public async Task<IActionResult> Update(int id)
        {
            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return RedirectToAction(nameof(Index));
            }

            var coach = await _coachRepository.GetOneAsync(
                c => c.Id == id && c.Section.GymId == gym.Id,
                includes: [c => c.Section]);

            if (coach == null)
            {
                TempData["Error"] = "Coach Not Found";
                return RedirectToAction(nameof(Index));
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
                SectionId = coach.SectionId,
                Sections = await GetSectionsAsync(gym.Id, coach.SectionId)
            };

            return View(coachVM);
        }

        [HttpPost]
        public async Task<IActionResult> Update(CoachVM coachVM)
        {
            var gym = await GetCurrentGymAsync();
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return RedirectToAction(nameof(Index));
            }

            if (coachVM.SectionId <= 0 || !await _sectionRepository.AnyAsync(s => s.Id == coachVM.SectionId && s.GymId == gym.Id))
            {
                ModelState.AddModelError("SectionId", "Please select an existing Section.");
            }

            if (!ModelState.IsValid)
            {
                coachVM.Sections = await GetSectionsAsync(gym.Id, coachVM.SectionId);
                return View(coachVM);
            }

            var coach = await _coachRepository.GetOneAsync(
                c => c.Id == coachVM.Id && c.Section.GymId == gym.Id,
                includes: [c => c.Section]);

            if (coach == null)
            {
                TempData["Error"] = "Coach Not Found";
                return RedirectToAction(nameof(Index));
            }

            coach.FName = coachVM.FName;
            coach.LName = coachVM.LName;
            coach.Bio = coachVM.Bio;
            coach.Price = coachVM.Price;
            coach.Status = coachVM.Status;
            coach.SectionId = coachVM.SectionId;

            string? newImageName = null;
            string? oldImageName = coach.MainImage;

            if (coachVM.ImageFile != null && coachVM.ImageFile.Length > 0)
            {
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "GymAdmin", "Images", "Coach");
                Directory.CreateDirectory(uploadsFolder);

                newImageName = $"{Guid.NewGuid()}{Path.GetExtension(coachVM.ImageFile.FileName)}";
                var imagePath = Path.Combine(uploadsFolder, newImageName);

                await using var fileStream = new FileStream(imagePath, FileMode.Create);
                await coachVM.ImageFile.CopyToAsync(fileStream);

                coach.MainImage = newImageName;
            }

            _coachRepository.Update(coach);
            await _coachRepository.CommitAsync();

            if (newImageName != null && !string.IsNullOrEmpty(oldImageName) && !oldImageName.Equals("Default.png", StringComparison.OrdinalIgnoreCase))
            {
                var oldImagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "GymAdmin", "Images", "Coach", Path.GetFileName(oldImageName));
                if (System.IO.File.Exists(oldImagePath))
                {
                    System.IO.File.Delete(oldImagePath);
                }
            }

            TempData["Successful"] = "Coach Updated Successfully";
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

            var coach = await _coachRepository.GetOneAsync(
                c => c.Id == id && c.Section.GymId == gym.Id,
                includes: [c => c.Section]);

            if (coach == null)
            {
                TempData["Error"] = "Coach Not Found";
                return RedirectToAction(nameof(Index));
            }

            var imageName = coach.MainImage;

            try
            {
                _coachRepository.Remove(coach);
                await _coachRepository.CommitAsync();
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "Cannot delete this Coach because it has related records.";
                return RedirectToAction(nameof(Index));
            }

            if (!string.IsNullOrEmpty(imageName) && !imageName.Equals("Default.png", StringComparison.OrdinalIgnoreCase))
            {
                var imagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "GymAdmin", "Images", "Coach", Path.GetFileName(imageName));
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