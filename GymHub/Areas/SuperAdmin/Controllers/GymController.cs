using GymHub.Data;
using GymHub.ViewModel.SuperAdmin;

namespace GymHub.Areas.SuperAdmin.Controllers
{
    [Area(CD.SUPERADMIN_AREA)]
    [Authorize(Roles = CD.SUPER_ADMIN)]
    public class GymController : Controller
    {
        private const int DefaultPageSize = 10;

        private readonly IRepository<Gym> _gymRepository;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly ILogger<GymController> _logger;
        private readonly IWebHostEnvironment _environment;

        public GymController(
            IRepository<Gym> gymRepository,
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context,
            ILogger<GymController> logger,
            IWebHostEnvironment environment)
        {
            _gymRepository = gymRepository;
            _userManager = userManager;
            _context = context;
            _logger = logger;
            _environment = environment;
        }

        private string GymImagesFolder =>
            Path.Combine(_environment.WebRootPath, "GymAdmin", "Images", "Gym");

        /// <summary>
        /// Reloads server-side display-only gallery values after a failed POST while
        /// keeping the user's submitted inputs intact.
        /// </summary>
        private static void PopulateGalleryDisplay(GymVM vm, Gym gym)
        {
            vm.MainImage = gym.MainImage;
            vm.AdminUserName ??= gym.GymAdmin?.UserName;
            vm.AdditionalPhones ??= new List<string?>();
            vm.AdditionalAddresses ??= new List<GymAddressInputVM>();
            vm.RemoveSubImageIds ??= new List<int>();
            vm.SubImages = gym.SubImages.OrderBy(si => si.Id).Select(si => new GymSubImageItemVM
            {
                Id = si.Id,
                SubImage = si.SubImage
            }).ToList();
        }

        private void CleanupSavedFiles(string? mainImageName, List<string> subImageNames)
        {
            ImageUploadHelper.Delete(GymImagesFolder, mainImageName);
            foreach (var name in subImageNames)
                ImageUploadHelper.Delete(GymImagesFolder, name);
        }

        [HttpGet]
        public async Task<IActionResult> Index(int page = 1, int pageSize = DefaultPageSize)
        {
            if (page < 1) page = 1;
            if (pageSize < 5 || pageSize > 100) pageSize = DefaultPageSize;

            var query = _gymRepository.Query(isTracked: false)
                .Include(g => g.GymAdmin)
                .Include(g => g.GymPhones)
                .OrderBy(g => g.Id);

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            if (totalPages > 0 && page > totalPages) page = totalPages;

            var gyms = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .AsNoTracking()
                .ToListAsync();

            var items = gyms.Select(g => new GymVM
            {
                Id = g.Id,
                Name = g.Name,
                Email = g.Email,
                Description = g.Description,
                MainImage = g.MainImage,
                PhoneNumber = g.GymPhones
                    .OrderBy(p => p.Id)
                    .Select(p => p.Phone)
                    .FirstOrDefault(p => !string.IsNullOrWhiteSpace(p)) ?? string.Empty,
                AdminUserId = g.AdminUserId,
                AdminUserName = g.GymAdmin?.UserName ?? g.GymAdmin?.Email
            }).ToList();

            var vm = new PagedResult<GymVM>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };

            ViewBag.Pager = new PagerVM
            {
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                Area = CD.SUPERADMIN_AREA,
                Controller = "Gym",
                Action = "Index"
            };

            return View(vm);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new GymVM());
        }

        [HttpPost]
        public async Task<IActionResult> Create(GymVM vm)
        {
            var email = vm.Email?.Trim() ?? string.Empty;
            var gymName = vm.Name?.Trim() ?? string.Empty;
            var phone = vm.PhoneNumber?.Trim() ?? string.Empty;
            var city = string.IsNullOrWhiteSpace(vm.City) ? null : vm.City.Trim();
            var street = string.IsNullOrWhiteSpace(vm.Street) ? null : vm.Street.Trim();

            vm.Name = gymName;
            vm.Email = email;
            vm.PhoneNumber = phone;
            vm.City = city;
            vm.Street = street;
            vm.AdditionalPhones ??= new List<string?>();
            vm.AdditionalAddresses ??= new List<GymAddressInputVM>();
            vm.RemoveSubImageIds ??= new List<int>();
            vm.SubImages ??= new List<GymSubImageItemVM>();

            if (string.IsNullOrWhiteSpace(vm.AdminPassword))
                ModelState.AddModelError(nameof(vm.AdminPassword), "Password is required for the gym admin account.");

            // The gym name cannot be an email; the admin username is generated from it without spaces.
            if (gymName.Contains('@'))
                ModelState.AddModelError(nameof(vm.Name), "Gym name cannot be an email address. Enter the email in the Email field.");

            if (!ImageUploadHelper.TryValidate(vm.ImageFile, out var imageError))
                ModelState.AddModelError(nameof(vm.ImageFile), imageError);

            foreach (var contactError in GymContactHelper.Validate(vm, existingRemainingSubImages: 0))
                ModelState.AddModelError(string.Empty, contactError);

            if (!ModelState.IsValid)
                return View(vm);

            if (await _userManager.FindByEmailAsync(email) != null)
            {
                ModelState.AddModelError(nameof(vm.Email), "This email is already registered.");
                return View(vm);
            }

            // The username is derived from the gym name with all spaces removed (e.g. "Hulk Gym" -> "HulkGym"),
            // and a numeric suffix (_1, _2, ...) is added automatically if it is already taken.
            var adminUserName = await GymUserNameHelper.MakeUniqueAsync(
                _userManager, GymUserNameHelper.FromGymName(gymName));

            // The email is kept in its own field only.
            var adminUser = new ApplicationUser
            {
                FullName = gymName,
                UserName = adminUserName,
                Email = email,
                PhoneNumber = phone,
                EmailConfirmed = true
            };

            var createUserResult = await _userManager.CreateAsync(adminUser, vm.AdminPassword!);
            if (!createUserResult.Succeeded)
            {
                foreach (var error in createUserResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                return View(vm);
            }

            var roleResult = await _userManager.AddToRoleAsync(adminUser, CD.GYM_ADMIN);
            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(adminUser);
                foreach (var error in roleResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                return View(vm);
            }

            var gym = new Gym
            {
                Name = gymName,
                Email = email,
                Description = vm.Description?.Trim() ?? string.Empty,
                AdminUserId = adminUser.Id
            };
            gym.GymPhones.Add(new GymPhone { Phone = phone });

            foreach (var extraPhone in GymContactHelper.NormalizePhones(vm.AdditionalPhones, phone))
                gym.GymPhones.Add(new GymPhone { Phone = extraPhone });

            if (!string.IsNullOrWhiteSpace(city) || street != null)
            {
                gym.GymAddresses.Add(new GymAddress
                {
                    Governorate = vm.Governorate,
                    City = city ?? string.Empty,
                    Street = street
                });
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

            string? savedFileName = null;
            var savedSubImageNames = new List<string>();
            try
            {
                if (vm.ImageFile is not null && vm.ImageFile.Length > 0)
                {
                    savedFileName = await ImageUploadHelper.SaveAsync(vm.ImageFile, GymImagesFolder);
                    gym.MainImage = savedFileName;
                }

                foreach (var file in (vm.SubImageFiles ?? new List<IFormFile>()).Where(f => f is not null && f.Length > 0))
                {
                    var subImageName = await ImageUploadHelper.SaveAsync(file, GymImagesFolder);
                    savedSubImageNames.Add(subImageName);
                    gym.SubImages.Add(new GymSubImage { SubImage = subImageName });
                }

                await _gymRepository.AddAsync(gym);
                await _gymRepository.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create gym {GymName}.", gymName);
                _ = await _userManager.DeleteAsync(adminUser);
                CleanupSavedFiles(savedFileName, savedSubImageNames);

                ModelState.AddModelError(string.Empty, "Failed to create gym. Please try again.");
                return View(vm);
            }

            TempData["Successful"] = "Gym and Admin Account Created Successfully";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Update(int id)
        {
            var gym = await _gymRepository.Query()
                .Include(g => g.GymAdmin)
                .Include(g => g.GymPhones)
                .Include(g => g.GymAddresses)
                .Include(g => g.SubImages)
                .AsSplitQuery()
                .FirstOrDefaultAsync(g => g.Id == id);

            if (gym == null)
            {
                TempData["Error"] = "Gym Not Found";
                return RedirectToAction(nameof(Index));
            }

            var phones = gym.GymPhones
                .OrderBy(p => p.Id)
                .Select(p => p.Phone)
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => p!)
                .ToList();
            var addresses = gym.GymAddresses.OrderBy(a => a.Id).ToList();
            var primaryAddress = addresses.FirstOrDefault();

            var vm = new GymVM
            {
                Id = gym.Id,
                Name = gym.Name,
                Email = gym.Email,
                Description = gym.Description,
                MainImage = gym.MainImage,
                PhoneNumber = phones.FirstOrDefault() ?? string.Empty,
                AdditionalPhones = phones.Skip(1).Select(p => (string?)p).ToList(),
                Governorate = primaryAddress?.Governorate ?? Governorate.Cairo,
                City = primaryAddress?.City,
                Street = primaryAddress?.Street,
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
                AdminUserId = gym.AdminUserId,
                AdminUserName = gym.GymAdmin?.UserName
            };

            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Update(GymVM vm)
        {
            vm.Name = vm.Name?.Trim() ?? string.Empty;
            vm.Email = vm.Email?.Trim() ?? string.Empty;
            vm.PhoneNumber = vm.PhoneNumber?.Trim() ?? string.Empty;
            vm.City = string.IsNullOrWhiteSpace(vm.City) ? null : vm.City.Trim();
            vm.Street = string.IsNullOrWhiteSpace(vm.Street) ? null : vm.Street.Trim();
            vm.AdditionalPhones ??= new List<string?>();
            vm.AdditionalAddresses ??= new List<GymAddressInputVM>();
            vm.RemoveSubImageIds ??= new List<int>();
            vm.SubImages ??= new List<GymSubImageItemVM>();

            if (vm.Name.Contains('@'))
                ModelState.AddModelError(nameof(vm.Name), "Gym name cannot be an email address.");

            if (!ImageUploadHelper.TryValidate(vm.ImageFile, out var imageError))
                ModelState.AddModelError(nameof(vm.ImageFile), imageError);

            var gymInDb = await _gymRepository.Query()
                .Include(g => g.GymAdmin)
                .Include(g => g.GymPhones)
                .Include(g => g.GymAddresses)
                .Include(g => g.SubImages)
                .AsSplitQuery()
                .FirstOrDefaultAsync(g => g.Id == vm.Id);

            if (gymInDb == null)
            {
                TempData["Error"] = "Gym Not Found";
                return RedirectToAction(nameof(Index));
            }

            // Only gallery images that belong to this gym can be removed via the form.
            var removableIds = gymInDb.SubImages.Select(si => si.Id).ToHashSet();
            vm.RemoveSubImageIds = vm.RemoveSubImageIds
                .Where(id => removableIds.Contains(id))
                .Distinct()
                .ToList();

            var keptGalleryCount = gymInDb.SubImages.Count(si => !vm.RemoveSubImageIds.Contains(si.Id));
            foreach (var contactError in GymContactHelper.Validate(vm, keptGalleryCount))
                ModelState.AddModelError(string.Empty, contactError);

            if (!ModelState.IsValid)
            {
                PopulateGalleryDisplay(vm, gymInDb);
                return View(vm);
            }

            ApplicationUser? adminUser = null;
            string? adminUserName = null;
            if (!string.IsNullOrEmpty(gymInDb.AdminUserId))
            {
                adminUser = await _userManager.FindByIdAsync(gymInDb.AdminUserId);
                if (adminUser != null)
                {
                    if (!string.Equals(adminUser.Email, vm.Email, StringComparison.OrdinalIgnoreCase))
                    {
                        var emailOwner = await _userManager.FindByEmailAsync(vm.Email);
                        if (emailOwner != null && emailOwner.Id != adminUser.Id)
                        {
                            ModelState.AddModelError(nameof(vm.Email), "This email is already registered.");
                            PopulateGalleryDisplay(vm, gymInDb);
                            return View(vm);
                        }
                    }

                    // Username always follows the gym name (never the email), with spaces removed.
                    // A suffix is added automatically if another account already owns the base username.
                    adminUserName = await GymUserNameHelper.MakeUniqueAsync(
                        _userManager, GymUserNameHelper.FromGymName(vm.Name), adminUser.Id);
                }
            }

            var oldImageName = gymInDb.MainImage;
            string? newImageName = null;
            if (vm.ImageFile is not null && vm.ImageFile.Length > 0)
            {
                try
                {
                    newImageName = await ImageUploadHelper.SaveAsync(vm.ImageFile, GymImagesFolder);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to save image for gym {GymId}.", vm.Id);
                    ModelState.AddModelError(nameof(vm.ImageFile), "Unable to save the uploaded image. Please try again.");
                    PopulateGalleryDisplay(vm, gymInDb);
                    return View(vm);
                }
            }

            var newSubImageNames = new List<string>();
            foreach (var file in (vm.SubImageFiles ?? new List<IFormFile>()).Where(f => f is not null && f.Length > 0))
            {
                try
                {
                    newSubImageNames.Add(await ImageUploadHelper.SaveAsync(file, GymImagesFolder));
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to save gallery image for gym {GymId}.", vm.Id);
                    CleanupSavedFiles(newImageName, newSubImageNames);
                    ModelState.AddModelError(nameof(vm.SubImageFiles), "Unable to save an uploaded gallery image. Please try again.");
                    PopulateGalleryDisplay(vm, gymInDb);
                    return View(vm);
                }
            }

            var removedSubImages = gymInDb.SubImages
                .Where(si => vm.RemoveSubImageIds.Contains(si.Id))
                .ToList();

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                if (adminUser != null)
                {
                    adminUser.Email = vm.Email;
                    adminUser.UserName = adminUserName ?? GymUserNameHelper.FromGymName(vm.Name);
                    adminUser.FullName = vm.Name;
                    adminUser.PhoneNumber = vm.PhoneNumber;

                    var updateResult = await _userManager.UpdateAsync(adminUser);
                    if (!updateResult.Succeeded)
                    {
                        await transaction.RollbackAsync();
                        CleanupSavedFiles(newImageName, newSubImageNames);
                        foreach (var error in updateResult.Errors)
                            ModelState.AddModelError(string.Empty, error.Description);
                        PopulateGalleryDisplay(vm, gymInDb);
                        return View(vm);
                    }
                }

                gymInDb.Name = vm.Name;
                gymInDb.Email = vm.Email;
                gymInDb.Description = vm.Description?.Trim() ?? string.Empty;
                if (newImageName != null)
                {
                    gymInDb.MainImage = newImageName;
                }

                // Primary phone + additional phones.
                var existingPhones = gymInDb.GymPhones.OrderBy(p => p.Id).ToList();
                var phoneRow = existingPhones.FirstOrDefault();
                if (phoneRow == null)
                    gymInDb.GymPhones.Add(new GymPhone { Phone = vm.PhoneNumber });
                else
                    phoneRow.Phone = vm.PhoneNumber;

                foreach (var extraPhone in existingPhones.Skip(1))
                {
                    gymInDb.GymPhones.Remove(extraPhone);
                    _context.GymPhones.Remove(extraPhone);
                }

                foreach (var extraPhoneNumber in GymContactHelper.NormalizePhones(vm.AdditionalPhones, vm.PhoneNumber))
                    gymInDb.GymPhones.Add(new GymPhone { Phone = extraPhoneNumber });

                // Replace all addresses with the submitted primary + additional list.
                foreach (var existingAddress in gymInDb.GymAddresses.ToList())
                {
                    gymInDb.GymAddresses.Remove(existingAddress);
                    _context.GymAddresses.Remove(existingAddress);
                }

                if (!string.IsNullOrWhiteSpace(vm.City) || vm.Street != null)
                {
                    gymInDb.GymAddresses.Add(new GymAddress
                    {
                        Governorate = vm.Governorate,
                        City = vm.City ?? string.Empty,
                        Street = vm.Street
                    });
                }

                foreach (var extraAddress in GymContactHelper.NormalizeAddresses(vm.AdditionalAddresses))
                {
                    gymInDb.GymAddresses.Add(new GymAddress
                    {
                        Governorate = extraAddress.Governorate,
                        City = extraAddress.City ?? string.Empty,
                        Street = extraAddress.Street
                    });
                }

                // Gallery: remove selected images and append the new uploads.
                foreach (var removed in removedSubImages)
                {
                    gymInDb.SubImages.Remove(removed);
                    _context.GymSubImages.Remove(removed);
                }

                foreach (var subImageName in newSubImageNames)
                    gymInDb.SubImages.Add(new GymSubImage { SubImage = subImageName });

                _gymRepository.Update(gymInDb);
                await _gymRepository.CommitAsync();
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Failed to update gym {GymId}.", vm.Id);
                CleanupSavedFiles(newImageName, newSubImageNames);
                ModelState.AddModelError(string.Empty, "Failed to update gym. Please try again.");
                PopulateGalleryDisplay(vm, gymInDb);
                return View(vm);
            }

            // Delete the replaced/removed files only after the database change has been committed.
            if (newImageName != null)
            {
                ImageUploadHelper.Delete(GymImagesFolder, oldImageName);
            }
            foreach (var removed in removedSubImages)
            {
                ImageUploadHelper.Delete(GymImagesFolder, removed.SubImage);
            }

            TempData["Successful"] = "Gym Updated Successfully";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> ResetPassword(int id)
        {
            var gym = await _gymRepository.GetOneAsync(g => g.Id == id, isTracked: false);
            if (gym == null)
            {
                TempData["Error"] = "Gym Not Found";
                return RedirectToAction(nameof(Index));
            }

            var adminUser = !string.IsNullOrEmpty(gym.AdminUserId)
                ? await _userManager.FindByIdAsync(gym.AdminUserId)
                : null;
            if (adminUser == null)
            {
                TempData["Error"] = "This gym does not have a linked admin account.";
                return RedirectToAction(nameof(Index));
            }

            return View(new ResetGymAdminPasswordVM
            {
                GymId = gym.Id,
                GymName = gym.Name,
                AdminEmail = adminUser.UserName ?? adminUser.Email ?? string.Empty
            });
        }

        [HttpPost]
        public async Task<IActionResult> ResetPassword(ResetGymAdminPasswordVM vm)
        {
            var gym = await _gymRepository.GetOneAsync(g => g.Id == vm.GymId, isTracked: false);
            if (gym == null)
            {
                TempData["Error"] = "Gym Not Found";
                return RedirectToAction(nameof(Index));
            }

            var adminUser = !string.IsNullOrEmpty(gym.AdminUserId)
                ? await _userManager.FindByIdAsync(gym.AdminUserId)
                : null;
            if (adminUser == null)
            {
                TempData["Error"] = "This gym does not have a linked admin account.";
                return RedirectToAction(nameof(Index));
            }

            vm.GymName = gym.Name;
            vm.AdminEmail = adminUser.UserName ?? adminUser.Email ?? string.Empty;

            if (!ModelState.IsValid)
                return View(vm);

            var token = await _userManager.GeneratePasswordResetTokenAsync(adminUser);
            var result = await _userManager.ResetPasswordAsync(adminUser, token, vm.NewPassword);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return View(vm);
            }

            TempData["Successful"] = $"Password reset successfully for {vm.AdminEmail}.";
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Deletes a gym with everything that belongs to it (no restrictions).</summary>
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var gym = await _gymRepository.GetOneAsync(g => g.Id == id, isTracked: false);
            if (gym == null)
            {
                TempData["Error"] = "Gym Not Found";
                return RedirectToAction(nameof(Index));
            }

            var gymToDelete = await _gymRepository.Query(isTracked: false)
                .Include(g => g.SubImages)
                .AsNoTracking()
                .FirstOrDefaultAsync(g => g.Id == id);
            var imageName = gymToDelete?.MainImage;
            var subImageNames = gymToDelete?.SubImages
                .Select(si => si.SubImage)
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct()
                .ToList() ?? new List<string>();
            var brandImageNames = await _context.Brands
                .Where(b => b.GymId == id && b.MainImage != null && b.MainImage != "")
                .Select(b => b.MainImage!)
                .Distinct()
                .ToListAsync();
            var adminUserId = gym.AdminUserId;

            try
            {
                await using var transaction = await _context.Database.BeginTransactionAsync();

                // Orders & their subscriptions for this gym.
                await _context.OrderProducts.Where(op => op.Order!.GymId == id).ExecuteDeleteAsync();
                await _context.Subscriptions.Where(s => s.Order!.GymId == id).ExecuteDeleteAsync();
                await _context.CoachSubscriptions.Where(cs => cs.Order!.GymId == id).ExecuteDeleteAsync();
                await _context.Orders.Where(o => o.GymId == id).ExecuteDeleteAsync();

                // Remaining subscriptions that point at this gym's packages/coaches directly.
                await _context.Subscriptions.Where(s => s.Package!.Section!.GymId == id).ExecuteDeleteAsync();
                await _context.CoachSubscriptions.Where(cs => cs.Coach!.Section!.GymId == id).ExecuteDeleteAsync();

                // Carts (one per gym) and their line items.
                await _context.CartProducts.Where(cp => cp.Cart!.GymId == id || cp.Product!.GymId == id).ExecuteDeleteAsync();
                await _context.CartCoaches.Where(cc => cc.Cart!.GymId == id || cc.Coach!.Section!.GymId == id).ExecuteDeleteAsync();
                await _context.Carts.Where(c => c.GymId == id).ExecuteDeleteAsync();

                // Order lines in other gyms' orders that reference this gym's products.
                await _context.OrderProducts.Where(op => op.Product!.GymId == id).ExecuteDeleteAsync();

                await _context.Reviews.Where(r => r.GymId == id).ExecuteDeleteAsync();
                await _context.Packages.Where(p => p.Section!.GymId == id).ExecuteDeleteAsync();
                await _context.Coaches.Where(c => c.Section!.GymId == id).ExecuteDeleteAsync();
                await _context.Sections.Where(s => s.GymId == id).ExecuteDeleteAsync();

                // Products and their variants.
                await _context.ProductSizes.Where(ps => ps.Product!.GymId == id).ExecuteDeleteAsync();
                await _context.ProductColors.Where(pc => pc.Product!.GymId == id).ExecuteDeleteAsync();
                await _context.ProductSubImages.Where(psi => psi.Product!.GymId == id).ExecuteDeleteAsync();
                await _context.Products.Where(p => p.GymId == id).ExecuteDeleteAsync();

                // The gym's own store brands and categories (now owned per gym).
                await _context.Brands.Where(b => b.GymId == id).ExecuteDeleteAsync();
                await _context.Categories.Where(c => c.GymId == id).ExecuteDeleteAsync();

                await _context.GymSubImages.Where(si => si.GymId == id).ExecuteDeleteAsync();
                await _context.GymAddresses.Where(a => a.GymId == id).ExecuteDeleteAsync();
                await _context.GymPhones.Where(p => p.GymId == id).ExecuteDeleteAsync();
                await _context.GymSocialMedias.Where(s => s.GymId == id).ExecuteDeleteAsync();
                await _context.Gyms.Where(g => g.Id == id).ExecuteDeleteAsync();

                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete gym {GymId}.", id);
                TempData["Error"] = "Failed to delete this gym. Please try again.";
                return RedirectToAction(nameof(Index));
            }

            // Cascade delete removes everything tied to the gym; now remove its admin login account.
            if (!string.IsNullOrEmpty(adminUserId))
            {
                var adminUser = await _userManager.FindByIdAsync(adminUserId);
                if (adminUser != null)
                {
                    var deleteResult = await _userManager.DeleteAsync(adminUser);
                    if (!deleteResult.Succeeded)
                    {
                        _logger.LogWarning(
                            "Gym {GymId} was deleted but its admin user {AdminUserId} could not be removed: {Errors}",
                            id,
                            adminUserId,
                            string.Join("; ", deleteResult.Errors.Select(e => e.Description)));
                        TempData["Error"] = "Gym deleted, but the admin account could not be removed. Please remove it from Users.";
                    }
                }
            }

            ImageUploadHelper.Delete(GymImagesFolder, imageName);
            foreach (var subImageName in subImageNames)
                ImageUploadHelper.Delete(GymImagesFolder, subImageName);

            var brandImagesFolder = Path.Combine(_environment.WebRootPath, "GymAdmin", "Images", "Brand");
            foreach (var brandImageName in brandImageNames)
            {
                if (!string.Equals(brandImageName, ImageUploadHelper.DefaultImageName, StringComparison.OrdinalIgnoreCase))
                    ImageUploadHelper.Delete(brandImagesFolder, brandImageName);
            }

            if (TempData["Error"] == null)
            {
                TempData["Successful"] = "Gym Deleted Successfully";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
