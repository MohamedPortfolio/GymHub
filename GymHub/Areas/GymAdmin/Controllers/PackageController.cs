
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
    public class PackageController : Controller
    {
        private readonly IRepository<Package> _packageRepository;
        private readonly IRepository<Section> _sectionRepository;

        public PackageController(
            IRepository<Package> packageRepository,
            IRepository<Section> sectionRepository)
        {
            _packageRepository = packageRepository;
            _sectionRepository = sectionRepository;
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

        // Index
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var packages = await _packageRepository.GetListAsync(
                includes: new System.Linq.Expressions.Expression<Func<Package, object>>[]
                {
                    p => p.Section
                }
            );

            var packageVM = packages.Select(p => new PackageVM
            {
                Id = p.Id,
                Title = p.Title,
                Price = p.Price,
                Status = p.Status,
                Invitation = p.Invitation,
                Freeze = p.Freeze,
                Massage = p.Massage,
                Spa = p.Spa,
                Duration = p.Duration,
                SectionId = p.SectionId,
                SectionName = p.Section != null ? p.Section.Name : "Not Found"
            }).ToList();

            return View(packageVM);
        }

        // Create GET
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadSections();
            return View();
        }

        // Create POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PackageVM packageVM)
        {
            if (packageVM.SectionId <= 0)
            {
                ModelState.AddModelError(
                    "SectionId",
                    "Please select a Section."
                );
            }

            var sectionExists = await _sectionRepository.AnyAsync(
                s => s.Id == packageVM.SectionId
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
                await LoadSections(packageVM.SectionId);
                return View(packageVM);
            }

            var package = new Package
            {
                Title = packageVM.Title,
                Price = packageVM.Price,
                Status = packageVM.Status,
                Invitation = packageVM.Invitation,
                Freeze = packageVM.Freeze,
                Massage = packageVM.Massage,
                Spa = packageVM.Spa,
                Duration = packageVM.Duration,
                SectionId = packageVM.SectionId
            };

            await _packageRepository.AddAsync(package);
            await _packageRepository.CommitAsync();

            TempData["Successful"] = "Package Created Successfully";

            return RedirectToAction(nameof(Index));
        }

        // Edit GET
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var package = await _packageRepository.GetOneAsync(
                p => p.Id == id
            );

            if (package == null)
            {
                return NotFound();
            }

            var packageVM = new PackageVM
            {
                Id = package.Id,
                Title = package.Title,
                Price = package.Price,
                Status = package.Status,
                Invitation = package.Invitation,
                Freeze = package.Freeze,
                Massage = package.Massage,
                Spa = package.Spa,
                Duration = package.Duration,
                SectionId = package.SectionId
            };

            await LoadSections(package.SectionId);

            return View(packageVM);
        }

        // Edit POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(PackageVM packageVM)
        {
            if (packageVM.SectionId <= 0)
            {
                ModelState.AddModelError(
                    "SectionId",
                    "Please select a Section."
                );
            }

            var sectionExists = await _sectionRepository.AnyAsync(
                s => s.Id == packageVM.SectionId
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
                await LoadSections(packageVM.SectionId);
                return View(packageVM);
            }

            var package = await _packageRepository.GetOneAsync(
                p => p.Id == packageVM.Id
            );

            if (package == null)
            {
                return NotFound();
            }

            package.Title = packageVM.Title;
            package.Price = packageVM.Price;
            package.Status = packageVM.Status;
            package.Invitation = packageVM.Invitation;
            package.Freeze = packageVM.Freeze;
            package.Massage = packageVM.Massage;
            package.Spa = packageVM.Spa;
            package.Duration = packageVM.Duration;
            package.SectionId = packageVM.SectionId;

            _packageRepository.Update(package);
            await _packageRepository.CommitAsync();

            TempData["Successful"] = "Package Updated Successfully";

            return RedirectToAction(nameof(Index));
        }

        // Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var package = await _packageRepository.GetOneAsync(
                p => p.Id == id
            );

            if (package == null)
            {
                return NotFound();
            }

            try
            {
                _packageRepository.Remove(package);
                await _packageRepository.CommitAsync();
            }
            catch (DbUpdateException)
            {
                TempData["Error"] =
                    "Cannot delete this Package because it has related records.";

                return RedirectToAction(nameof(Index));
            }

            TempData["Successful"] = "Package Deleted Successfully";

            return RedirectToAction(nameof(Index));
        }
    }
}
