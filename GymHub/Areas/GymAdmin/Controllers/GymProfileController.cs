using GymHub.Data;
using GymHub.Utilities;
using GymHub.ViewModel.GymAdmin;

namespace GymHub.Areas.GymAdmin.Controllers
{
    [Area(CD.GYMADMIN_AREA)]
    [Authorize(Roles = CD.GYM_ADMIN)]
    public class GymProfileController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IRepository<Gym> _gymRepository;
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<GymProfileController> _logger;

        public GymProfileController(
            UserManager<ApplicationUser> userManager,
            IRepository<Gym> gymRepository,
            ApplicationDbContext context,
            IWebHostEnvironment environment,
            ILogger<GymProfileController> logger)
        {
            _userManager = userManager;
            _gymRepository = gymRepository;
            _context = context;
            _environment = environment;
            _logger = logger;
        }

        private string GymImagesFolder =>
            Path.Combine(_environment.WebRootPath, "GymAdmin", "Images", "Gym");

        private string? CurrentUserId => _userManager.GetUserId(User);

        private Task<Gym?> LoadCurrentGymAsync(bool tracked)
        {
            var userId = CurrentUserId;
            if (string.IsNullOrEmpty(userId))
                return Task.FromResult<Gym?>(null);

            return _gymRepository.Query(isTracked: tracked)
                .Include(g => g.GymPhones)
                .Include(g => g.GymAddresses)
                .Include(g => g.GymSocialMedias)
                .Include(g => g.SubImages)
                .AsSplitQuery()
                .FirstOrDefaultAsync(g => g.AdminUserId == userId);
        }

        private static GymProfileVM ToVM(Gym gym)
        {
            var phones = gym.GymPhones
                .OrderBy(p => p.Id)
                .Select(p => p.Phone)
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => p!)
                .ToList();
            var addresses = gym.GymAddresses.OrderBy(a => a.Id).ToList();
            var address = addresses.FirstOrDefault();
            var social = gym.GymSocialMedias.OrderBy(s => s.Id).FirstOrDefault();

            return new GymProfileVM
            {
                Id = gym.Id,
                Name = gym.Name,
                Email = gym.Email,
                PhoneNumber = phones.FirstOrDefault() ?? string.Empty,
                AdditionalPhones = phones.Skip(1).Select(p => (string?)p).ToList(),
                Description = gym.Description,
                Governorate = address?.Governorate ?? Governorate.Cairo,
                City = address?.City ?? string.Empty,
                Street = address?.Street,
                AdditionalAddresses = addresses.Skip(1).Select(a => new GymAddressInputVM
                {
                    Governorate = a.Governorate,
                    City = a.City,
                    Street = a.Street
                }).ToList(),
                SubImages = gym.SubImages.OrderBy(si => si.Id).Select(si => new GymSubImageItemVM
                {
                    Id = si.Id,
                    SubImage = si.SubImage
                }).ToList(),
                Facebook = social?.Facebook,
                Twitter = social?.Twitter,
                Instagram = social?.Instagram,
                MainImage = gym.MainImage
            };
        }

        /// <summary>
        /// Reloads server-side display-only values (current saved gallery) after a failed POST
        /// while keeping the user's submitted inputs in place.
        /// </summary>
        private static void EnsureContactDisplay(GymProfileVM vm, Gym gym)
        {
            vm.Id = gym.Id;
            vm.MainImage = gym.MainImage;
            vm.AdditionalPhones ??= new List<string?>();
            vm.AdditionalAddresses ??= new List<GymAddressInputVM>();
            vm.RemoveSubImageIds ??= new List<int>();
            vm.SubImages = gym.SubImages.OrderBy(si => si.Id).Select(si => new GymSubImageItemVM
            {
                Id = si.Id,
                SubImage = si.SubImage
            }).ToList();
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var gym = await LoadCurrentGymAsync(tracked: false);
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return RedirectToAction("Index", "Home", new { area = CD.GYMADMIN_AREA });
            }

            return View(ToVM(gym));
        }

        [HttpPost]
        public async Task<IActionResult> Update(GymProfileVM vm)
        {
            var gym = await LoadCurrentGymAsync(tracked: true);
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return RedirectToAction("Index", "Home", new { area = CD.GYMADMIN_AREA });
            }

            vm.Id = gym.Id;
            vm.MainImage = gym.MainImage;
            vm.Name = vm.Name?.Trim() ?? string.Empty;
            vm.Email = vm.Email?.Trim() ?? string.Empty;
            vm.PhoneNumber = vm.PhoneNumber?.Trim() ?? string.Empty;
            vm.City = vm.City?.Trim() ?? string.Empty;
            vm.Street = string.IsNullOrWhiteSpace(vm.Street) ? null : vm.Street.Trim();
            vm.AdditionalPhones ??= new List<string?>();
            vm.AdditionalAddresses ??= new List<GymAddressInputVM>();
            vm.RemoveSubImageIds ??= new List<int>();
            vm.SubImages ??= new List<GymSubImageItemVM>();

            if (vm.Name.Contains('@'))
                ModelState.AddModelError(nameof(vm.Name), "Gym name cannot be an email address.");

            if (!ImageUploadHelper.TryValidate(vm.ImageFile, out var imageError))
                ModelState.AddModelError(nameof(vm.ImageFile), imageError);

            // Only gallery images that belong to this gym can be removed via the form.
            var removableIds = gym.SubImages.Select(si => si.Id).ToHashSet();
            vm.RemoveSubImageIds = vm.RemoveSubImageIds
                .Where(id => removableIds.Contains(id))
                .Distinct()
                .ToList();

            var keptGalleryCount = gym.SubImages.Count(si => !vm.RemoveSubImageIds.Contains(si.Id));
            foreach (var contactError in GymContactHelper.Validate(vm, keptGalleryCount))
                ModelState.AddModelError(string.Empty, contactError);

            if (!ModelState.IsValid)
            {
                EnsureContactDisplay(vm, gym);
                return View(nameof(Index), vm);
            }

            var adminUser = !string.IsNullOrEmpty(gym.AdminUserId)
                ? await _userManager.FindByIdAsync(gym.AdminUserId)
                : null;

            var newEmail = vm.Email;
            if (adminUser != null && !string.Equals(adminUser.Email, newEmail, StringComparison.OrdinalIgnoreCase))
            {
                var emailOwner = await _userManager.FindByEmailAsync(newEmail);
                if (emailOwner != null && emailOwner.Id != adminUser.Id)
                {
                    ModelState.AddModelError(nameof(vm.Email), "This email is already used by another account.");
                    EnsureContactDisplay(vm, gym);
                    return View(nameof(Index), vm);
                }
            }

            // The admin username always follows the gym name (never the email), with spaces removed.
            // A suffix is added automatically if another account already owns the base username.
            var adminUserName = adminUser == null
                ? null
                : await GymUserNameHelper.MakeUniqueAsync(
                    _userManager, GymUserNameHelper.FromGymName(vm.Name), adminUser.Id);

            // Save the new profile photo (optional).
            string? newImageName = null;
            if (vm.ImageFile is not null && vm.ImageFile.Length > 0)
            {
                try
                {
                    newImageName = await ImageUploadHelper.SaveAsync(vm.ImageFile, GymImagesFolder);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to save image for gym {GymId}.", gym.Id);
                    ModelState.AddModelError(nameof(vm.ImageFile), "Unable to save the uploaded image. Please try again.");
                    EnsureContactDisplay(vm, gym);
                    return View(nameof(Index), vm);
                }
            }

            // Save the newly uploaded gallery images (optional, multiple).
            var newSubImageNames = new List<string>();
            foreach (var file in (vm.SubImageFiles ?? new List<IFormFile>()).Where(f => f is not null && f.Length > 0))
            {
                try
                {
                    newSubImageNames.Add(await ImageUploadHelper.SaveAsync(file, GymImagesFolder));
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to save gallery image for gym {GymId}.", gym.Id);
                    foreach (var saved in newSubImageNames)
                        ImageUploadHelper.Delete(GymImagesFolder, saved);
                    ImageUploadHelper.Delete(GymImagesFolder, newImageName);
                    ModelState.AddModelError(nameof(vm.SubImageFiles), "Unable to save an uploaded gallery image. Please try again.");
                    EnsureContactDisplay(vm, gym);
                    return View(nameof(Index), vm);
                }
            }

            var oldImageName = gym.MainImage;
            var removedSubImages = gym.SubImages
                .Where(si => vm.RemoveSubImageIds.Contains(si.Id))
                .ToList();

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // The admin login account shares the gym's name, email and phone.
                if (adminUser != null)
                {
                    adminUser.FullName = vm.Name;
                    adminUser.Email = newEmail;
                    adminUser.PhoneNumber = vm.PhoneNumber;
                    adminUser.UserName = adminUserName ?? GymUserNameHelper.FromGymName(vm.Name);

                    var updateResult = await _userManager.UpdateAsync(adminUser);
                    if (!updateResult.Succeeded)
                    {
                        await transaction.RollbackAsync();
                        CleanupNewFiles(newImageName, newSubImageNames);
                        foreach (var error in updateResult.Errors)
                            ModelState.AddModelError(string.Empty, error.Description);
                        EnsureContactDisplay(vm, gym);
                        return View(nameof(Index), vm);
                    }
                }

                gym.Name = vm.Name;
                gym.Email = newEmail;
                gym.Description = vm.Description?.Trim() ?? string.Empty;
                if (newImageName != null)
                    gym.MainImage = newImageName;

                // Primary phone (shared with the admin account).
                var existingPhones = gym.GymPhones.OrderBy(p => p.Id).ToList();
                var primaryPhone = existingPhones.FirstOrDefault();
                if (primaryPhone == null)
                {
                    gym.GymPhones.Add(new GymPhone { Phone = vm.PhoneNumber });
                }
                else
                {
                    primaryPhone.Phone = vm.PhoneNumber;
                }

                // Additional phones: replace the non-primary numbers with the submitted list.
                foreach (var extraPhone in existingPhones.Skip(1))
                {
                    gym.GymPhones.Remove(extraPhone);
                    _context.GymPhones.Remove(extraPhone);
                }

                foreach (var extraPhoneNumber in GymContactHelper.NormalizePhones(vm.AdditionalPhones, vm.PhoneNumber))
                    gym.GymPhones.Add(new GymPhone { Phone = extraPhoneNumber });

                // Primary address.
                var existingAddresses = gym.GymAddresses.OrderBy(a => a.Id).ToList();
                var address = existingAddresses.FirstOrDefault();
                if (address == null)
                {
                    gym.GymAddresses.Add(new GymAddress
                    {
                        Governorate = vm.Governorate,
                        City = vm.City,
                        Street = vm.Street
                    });
                }
                else
                {
                    address.Governorate = vm.Governorate;
                    address.City = vm.City;
                    address.Street = vm.Street;
                }

                // Additional addresses: replace the non-primary addresses with the submitted list.
                foreach (var extraAddress in existingAddresses.Skip(1))
                {
                    gym.GymAddresses.Remove(extraAddress);
                    _context.GymAddresses.Remove(extraAddress);
                }

                foreach (var extraAddress in GymContactHelper.NormalizeAddresses(vm.AdditionalAddresses))
                {
                    gym.GymAddresses.Add(new GymAddress
                    {
                        Governorate = extraAddress.Governorate,
                        City = extraAddress.City ?? string.Empty,
                        Street = extraAddress.Street
                    });
                }

                // Social links.
                var social = gym.GymSocialMedias.OrderBy(s => s.Id).FirstOrDefault();
                var facebook = NormalizeOptional(vm.Facebook);
                var twitter = NormalizeOptional(vm.Twitter);
                var instagram = NormalizeOptional(vm.Instagram);
                if (social == null)
                {
                    if (facebook != null || twitter != null || instagram != null)
                    {
                        gym.GymSocialMedias.Add(new GymSocialMedia
                        {
                            Facebook = facebook,
                            Twitter = twitter,
                            Instagram = instagram
                        });
                    }
                }
                else
                {
                    social.Facebook = facebook;
                    social.Twitter = twitter;
                    social.Instagram = instagram;
                }

                // Gallery: remove unchecked images and append newly uploaded ones.
                foreach (var removed in removedSubImages)
                {
                    gym.SubImages.Remove(removed);
                    _context.GymSubImages.Remove(removed);
                }

                foreach (var subImageName in newSubImageNames)
                    gym.SubImages.Add(new GymSubImage { SubImage = subImageName });

                _gymRepository.Update(gym);
                await _gymRepository.CommitAsync();
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                CleanupNewFiles(newImageName, newSubImageNames);
                _logger.LogError(ex, "Failed to update profile for gym {GymId}.", gym.Id);
                ModelState.AddModelError(string.Empty, "Failed to update gym profile. Please try again.");
                EnsureContactDisplay(vm, gym);
                return View(nameof(Index), vm);
            }

            // Delete replaced/removed files only after the database change has been committed.
            if (newImageName != null)
                ImageUploadHelper.Delete(GymImagesFolder, oldImageName);
            foreach (var removed in removedSubImages)
                ImageUploadHelper.Delete(GymImagesFolder, removed.SubImage);

            TempData["Successful"] = "Gym profile updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult ChangePassword()
        {
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(ChangePasswordVM vm)
        {
            var gym = await LoadCurrentGymAsync(tracked: false);
            if (gym == null)
            {
                TempData["Error"] = "No gym is assigned to your account.";
                return RedirectToAction("Index", "Home", new { area = CD.GYMADMIN_AREA });
            }

            if (!ModelState.IsValid)
            {
                ViewBag.ChangePasswordError = string.Join(" ",
                    ModelState.Values.SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .Where(m => !string.IsNullOrWhiteSpace(m)));
                ModelState.Clear();
                return View(nameof(Index), ToVM(gym));
            }

            var adminUser = !string.IsNullOrEmpty(gym.AdminUserId)
                ? await _userManager.FindByIdAsync(gym.AdminUserId)
                : null;
            if (adminUser == null)
            {
                ViewBag.ChangePasswordError = "No admin account is linked to this gym.";
                return View(nameof(Index), ToVM(gym));
            }

            var result = await _userManager.ChangePasswordAsync(adminUser, vm.CurrentPassword, vm.NewPassword);
            if (!result.Succeeded)
            {
                ViewBag.ChangePasswordError = string.Join(" ", result.Errors.Select(e => e.Description));
                return View(nameof(Index), ToVM(gym));
            }

            TempData["Successful"] = "Password changed successfully.";
            return RedirectToAction(nameof(Index));
        }

        private void CleanupNewFiles(string? newImageName, List<string> newSubImageNames)
        {
            ImageUploadHelper.Delete(GymImagesFolder, newImageName);
            foreach (var saved in newSubImageNames)
                ImageUploadHelper.Delete(GymImagesFolder, saved);
        }

        private static string? NormalizeOptional(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
