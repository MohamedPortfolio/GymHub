using CustomerEntity = GymHub.Models.Customer;
using GymHub.Utilities;
using GymHub.ViewModel.Customer;

namespace GymHub.Areas.Customer.Controllers
{
    [Area(CD.CUSTOMER_AREA)]
    [Authorize(Roles = CD.CUSTOMER)]
    public class ProfileController : CustomerControllerBase
    {
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<ProfileController> _logger;

        public ProfileController(
            UserManager<ApplicationUser> userManager,
            IRepository<CustomerEntity> customerRepository,
            IRepository<Cart> cartRepository,
            IWebHostEnvironment environment,
            ILogger<ProfileController> logger)
            : base(userManager, customerRepository, cartRepository)
        {
            _environment = environment;
            _logger = logger;
        }

        private string ProfileImagesFolder =>
            Path.Combine(_environment.WebRootPath, "Customer", "Images", "Profile");

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var customer = await GetCurrentCustomerAsync();
            if (customer == null)
                return MissingCustomerProfile();

            var user = !string.IsNullOrEmpty(customer.UserId)
                ? await UserManager.FindByIdAsync(customer.UserId)
                : null;

            var vm = new ProfileVM
            {
                FName = customer.FName,
                LName = customer.LName,
                Email = customer.Email,
                UserName = user?.UserName,
                JoinDate = customer.JoinDate,
                MainImage = customer.MainImage,
                Phone = customer.Phone ?? string.Empty,
                Address = customer.Address,
                BirthDate = customer.BirthDate,
                Gender = customer.Gender
            };

            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Update(ProfileVM vm)
        {
            var customer = await GetCurrentCustomerAsync();
            if (customer == null)
                return MissingCustomerProfile();

            var user = !string.IsNullOrEmpty(customer.UserId)
                ? await UserManager.FindByIdAsync(customer.UserId)
                : null;

            // Email, username and join date are read-only and always come from the database.
            vm.Email = customer.Email;
            vm.UserName = user?.UserName;
            vm.JoinDate = customer.JoinDate;
            vm.MainImage = customer.MainImage;

            if (!ImageUploadHelper.TryValidate(vm.ImageFile, out var imageError))
                ModelState.AddModelError(nameof(vm.ImageFile), imageError);

            if (!ModelState.IsValid)
                return View(nameof(Index), vm);

            string? newImageName = null;
            if (vm.ImageFile is not null && vm.ImageFile.Length > 0)
            {
                try
                {
                    newImageName = await ImageUploadHelper.SaveAsync(vm.ImageFile, ProfileImagesFolder);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to save profile photo for customer {CustomerId}.", customer.Id);
                    ModelState.AddModelError(nameof(vm.ImageFile), "Unable to save the uploaded photo. Please try again.");
                    return View(nameof(Index), vm);
                }
            }

            var oldImageName = customer.MainImage;

            customer.FName = vm.FName.Trim();
            customer.LName = vm.LName.Trim();
            customer.Phone = vm.Phone.Trim();
            customer.Address = vm.Address.Trim();
            customer.BirthDate = vm.BirthDate;
            customer.Gender = vm.Gender;

            if (newImageName != null)
            {
                customer.MainImage = newImageName;
            }
            else if (vm.RemoveImage)
            {
                customer.MainImage = "Default.png";
            }

            try
            {
                CustomerRepository.Update(customer);
                await CustomerRepository.CommitAsync();
            }
            catch (Exception ex)
            {
                ImageUploadHelper.Delete(ProfileImagesFolder, newImageName);
                _logger.LogError(ex, "Failed to update profile for customer {CustomerId}.", customer.Id);
                ModelState.AddModelError(string.Empty, "Failed to update your profile. Please try again.");
                vm.MainImage = oldImageName;
                return View(nameof(Index), vm);
            }

            // Delete the previous photo only after the new state has been saved.
            if ((newImageName != null || vm.RemoveImage) &&
                !string.Equals(oldImageName, customer.MainImage, StringComparison.OrdinalIgnoreCase))
            {
                ImageUploadHelper.Delete(ProfileImagesFolder, oldImageName);
            }

            if (user != null)
            {
                var fullName = $"{customer.FName} {customer.LName}".Trim();
                if (!string.Equals(user.FullName, fullName, StringComparison.Ordinal))
                {
                    user.FullName = fullName;
                    await UserManager.UpdateAsync(user);
                }
            }

            TempData["Successful"] = "Profile updated successfully.";
            return RedirectToAction(nameof(Index));
        }
    }
}
