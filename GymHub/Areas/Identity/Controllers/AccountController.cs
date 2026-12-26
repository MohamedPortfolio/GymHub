using GymHub.Data;
using GymHub.ViewModel.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Caching.Memory;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;

namespace GymHub.Areas.Identity
{
    [Area(CD.IDENTITY_AREA)]
    public class AccountController : Controller
    {
        private const int OtpResendCooldownSeconds = 60;
        private static readonly TimeSpan ResetTicketLifetime = TimeSpan.FromMinutes(15);

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IEmailSender _emailSender;
        private readonly IRepository<Models.Customer> _customerRepository;
        private readonly IRepository<Cart> _cartRepository;
        private readonly IRepository<ApplicationUserOtp> _applicationUserOtpRepository;
        private readonly ApplicationDbContext _context;
        private readonly IMemoryCache _cache;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AccountController> _logger;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<IdentityRole> roleManager,
            IEmailSender emailSender,
            IRepository<Models.Customer> customerRepository,
            IRepository<Cart> cartRepository,
            IRepository<ApplicationUserOtp> applicationUserOtpRepository,
            ApplicationDbContext context,
            IMemoryCache cache,
            IConfiguration configuration,
            ILogger<AccountController> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _emailSender = emailSender;
            _customerRepository = customerRepository;
            _cartRepository = cartRepository;
            _applicationUserOtpRepository = applicationUserOtpRepository;
            _context = context;
            _cache = cache;
            _configuration = configuration;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [EnableRateLimiting("auth")]
        public async Task<IActionResult> Register(RegisterVM registerVM)
        {
            if (!ModelState.IsValid)
            {
                return View(registerVM);
            }

            var user = new ApplicationUser
            {
                FullName = registerVM.FName + " " + registerVM.LName,
                UserName = registerVM.UserName,
                Email = registerVM.Email,
                PhoneNumber = registerVM.Phone
            };

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var result = await _userManager.CreateAsync(user, registerVM.Password);
                if (!result.Succeeded)
                {
                    await transaction.RollbackAsync();
                    AddIdentityErrors(result);
                    return View(registerVM);
                }

                var roleResult = await _userManager.AddToRoleAsync(user, CD.CUSTOMER);
                if (!roleResult.Succeeded)
                {
                    await transaction.RollbackAsync();
                    AddIdentityErrors(roleResult);
                    return View(registerVM);
                }

                var customer = new Models.Customer
                {
                    FName = registerVM.FName,
                    LName = registerVM.LName,
                    Address = registerVM.Address,
                    BirthDate = registerVM.BirthDate,
                    Gender = registerVM.Gender,
                    Email = registerVM.Email,
                    Phone = registerVM.Phone,
                    UserId = user.Id
                };
                await _customerRepository.AddAsync(customer);
                await _customerRepository.CommitAsync();

                await transaction.CommitAsync();

                // Email delivery is best-effort: the account already exists, so an SMTP failure
                // must not return a 500 error. The user can request a new confirmation email later.
                await TrySendConfirmationEmailAsync(user);

                TempData["Successful"] = "Account created! Please check your email to confirm.";
                return RedirectToAction(nameof(Login));
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Registration failed for {Email}.", registerVM.Email);
                ModelState.AddModelError(string.Empty, "We couldn't create your account right now. Please try again.");
                return View(registerVM);
            }
        }

        [HttpGet]
        [EnableRateLimiting("auth-sensitive")]
        public async Task<IActionResult> ConfirmEmail(string id, string token)
        {
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(token))
            {
                TempData["Error"] = "Invalid confirmation link.";
                return RedirectToAction(nameof(Login));
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                TempData["Error"] = "Invalid or expired confirmation link.";
                return RedirectToAction(nameof(Login));
            }

            var result = await _userManager.ConfirmEmailAsync(user, token);

            if (!result.Succeeded)
            {
                TempData["Error"] = "Invalid or expired confirmation link.";
                return RedirectToAction(nameof(Login));
            }

            TempData["Successful"] = "Account Confirmed Successfully";
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult ResendEmailConfirmation()
        {
            return View();
        }

        [HttpPost]
        [EnableRateLimiting("auth-sensitive")]
        public async Task<IActionResult> ResendEmailConfirmation(ResendEmailConfirmationVM resendEmailConfirmationVM)
        {
            if (!ModelState.IsValid)
            {
                return View(resendEmailConfirmationVM);
            }

            var user = await FindUserByEmailOrNameAsync(resendEmailConfirmationVM.UserNameOrEmail);

            if (user != null && !user.EmailConfirmed)
            {
                await TrySendConfirmationEmailAsync(user);
            }

            // Always show the same response so the endpoint cannot be used to enumerate accounts.
            TempData["Successful"] = "If the account exists and is not confirmed, a confirmation email has been sent.";
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [EnableRateLimiting("auth")]
        public async Task<IActionResult> Login(LoginVM loginVM)
        {
            if (!ModelState.IsValid)
            {
                return View(loginVM);
            }

            var user = await FindUserByEmailOrNameAsync(loginVM.UserNameOrEmail);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid UserName Or Email Or Password");
                return View(loginVM);
            }

            var result = await _signInManager.PasswordSignInAsync(user, loginVM.Password, loginVM.RememberMe, true);
            if (result.IsLockedOut)
            {
                ModelState.AddModelError(string.Empty, "You are Locked Please Try again Later");
                return View(loginVM);
            }

            if (result.IsNotAllowed)
            {
                ModelState.AddModelError(string.Empty, "Email Is Not Confirmed Yet");
                return View(loginVM);
            }

            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, "Invalid UserName Or Email Or Password");
                return View(loginVM);
            }

            TempData["Successful"] = "Logged in successfully";

            if (await _userManager.IsInRoleAsync(user, CD.SUPER_ADMIN))
            {
                return RedirectToAction("Index", "Home", new { area = CD.SUPERADMIN_AREA });
            }

            if (await _userManager.IsInRoleAsync(user, CD.GYM_ADMIN))
            {
                return RedirectToAction("Index", "Home", new { area = CD.GYMADMIN_AREA });
            }

            return RedirectToAction("Index", "Home", new { area = CD.CUSTOMER_AREA });
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [EnableRateLimiting("auth-sensitive")]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordVM forgotPasswordVM)
        {
            if (!ModelState.IsValid)
            {
                return View(forgotPasswordVM);
            }

            var user = await FindUserByEmailOrNameAsync(forgotPasswordVM.UserNameOrEmail);

            // Always redirect to the same verification page shape (opaque id),
            // whether or not the account exists, to prevent account enumeration.
            var redirectUserId = user?.Id ?? Guid.NewGuid().ToString();

            if (user != null)
            {
                await IssueOtpAsync(user);
            }

            TempData["Successful"] = "If the account exists, a reset code has been sent. Please check your email.";
            return RedirectToAction(nameof(VerifyOtp), new { userId = redirectUserId });
        }

        [HttpGet]
        public IActionResult VerifyOtp(string userId)
        {
            return View(new VerifyOtpVM { UserId = userId });
        }

        [HttpPost]
        [EnableRateLimiting("auth-sensitive")]
        public async Task<IActionResult> VerifyOtp(VerifyOtpVM verifyOtpVM)
        {
            if (!ModelState.IsValid)
            {
                return View(verifyOtpVM);
            }

            var user = await _userManager.FindByIdAsync(verifyOtpVM.UserId);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid or expired code.");
                return View(verifyOtpVM);
            }

            var otp = await _applicationUserOtpRepository.Query()
                .Where(o => o.ApplicationUserId == user.Id && o.IsValid && o.ValidTo > DateTime.UtcNow)
                .OrderByDescending(o => o.CreatedAt)
                .FirstOrDefaultAsync();

            if (otp == null || !OtpMatches(otp, verifyOtpVM.OTP))
            {
                if (otp != null)
                {
                    otp.Attempts++;
                    if (otp.Attempts >= ApplicationUserOtp.MaxAttempts)
                    {
                        otp.IsValid = false;
                    }
                    await _applicationUserOtpRepository.CommitAsync();
                }

                ModelState.AddModelError(string.Empty, "Invalid or expired code.");
                return View(verifyOtpVM);
            }

            otp.IsValid = false;
            await _applicationUserOtpRepository.CommitAsync();

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var ticket = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            _cache.Set(GetResetTicketCacheKey(ticket), new ResetTicket(user.Id, token), ResetTicketLifetime);

            TempData["Successful"] = "Code verified successfully. Please set a new password.";
            return RedirectToAction(nameof(ResetPassword), new { ticket });
        }

        [HttpGet]
        public IActionResult ResetPassword(string? ticket)
        {
            if (string.IsNullOrWhiteSpace(ticket) ||
                !_cache.TryGetValue(GetResetTicketCacheKey(ticket), out ResetTicket? _))
            {
                TempData["Error"] = "The password reset link is invalid or has expired. Please request a new code.";
                return RedirectToAction(nameof(ForgotPassword));
            }

            return View(new ResetPasswordVM { Ticket = ticket });
        }

        [HttpPost]
        [EnableRateLimiting("auth-sensitive")]
        public async Task<IActionResult> ResetPassword(ResetPasswordVM resetPasswordVM)
        {
            if (!ModelState.IsValid)
            {
                return View(resetPasswordVM);
            }

            if (string.IsNullOrWhiteSpace(resetPasswordVM.Ticket) ||
                !_cache.TryGetValue(GetResetTicketCacheKey(resetPasswordVM.Ticket), out ResetTicket? ticket) ||
                ticket == null)
            {
                ModelState.AddModelError(string.Empty, "The password reset session has expired. Please request a new code.");
                return View(resetPasswordVM);
            }

            var user = await _userManager.FindByIdAsync(ticket.UserId);
            if (user == null)
            {
                _cache.Remove(GetResetTicketCacheKey(resetPasswordVM.Ticket));
                ModelState.AddModelError(string.Empty, "The password reset session is no longer valid.");
                return View(resetPasswordVM);
            }

            var result = await _userManager.ResetPasswordAsync(user, ticket.Token, resetPasswordVM.NewPassword);
            if (!result.Succeeded)
            {
                AddIdentityErrors(result);
                return View(resetPasswordVM);
            }

            _cache.Remove(GetResetTicketCacheKey(resetPasswordVM.Ticket));
            TempData["Successful"] = "Password reset successfully";
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        private sealed record ResetTicket(string UserId, string Token);

        private static string GetResetTicketCacheKey(string ticket) => $"password-reset-ticket:{ticket}";

        private async Task<ApplicationUser?> FindUserByEmailOrNameAsync(string userNameOrEmail)
        {
            var input = userNameOrEmail.Trim();
            return await _userManager.FindByEmailAsync(input) ??
                   await _userManager.FindByNameAsync(input);
        }

        private async Task IssueOtpAsync(ApplicationUser user)
        {
            var cooldownCutoff = DateTime.UtcNow.AddSeconds(-OtpResendCooldownSeconds);
            var sentRecently = await _applicationUserOtpRepository.AnyAsync(
                o => o.ApplicationUserId == user.Id && o.CreatedAt > cooldownCutoff);
            if (sentRecently)
            {
                return;
            }

            // Invalidate all previous OTPs before issuing a new one.
            var previousOtps = await _applicationUserOtpRepository.GetListAsync(
                o => o.ApplicationUserId == user.Id && o.IsValid);
            if (previousOtps.Any())
            {
                foreach (var oldOtp in previousOtps)
                {
                    oldOtp.IsValid = false;
                }
                await _applicationUserOtpRepository.CommitAsync();
            }

            var otp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            await _applicationUserOtpRepository.AddAsync(new ApplicationUserOtp(user.Id, otp));
            await _applicationUserOtpRepository.CommitAsync();

            try
            {
                await _emailSender.SendEmailAsync(
                    user.Email!,
                    "GymHub Reset password",
                    $"<h3>Use this code to reset your password: <strong>{otp}</strong></h3>" +
                    $"<p>The code expires in {ApplicationUserOtp.LifetimeMinutes} minutes.</p>");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send password reset OTP to {Email}.", user.Email);
            }
        }

        private static bool OtpMatches(ApplicationUserOtp otp, string input)
        {
            if (string.IsNullOrEmpty(otp.OTP) || otp.OTP.Length != 64)
            {
                return false;
            }

            try
            {
                var expected = Convert.FromHexString(otp.OTP);
                var actual = SHA256.HashData(Encoding.UTF8.GetBytes(input));
                return CryptographicOperations.FixedTimeEquals(expected, actual);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        private async Task<bool> TrySendConfirmationEmailAsync(ApplicationUser user)
        {
            try
            {
                var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                var link = BuildAbsoluteLink(
                    nameof(ConfirmEmail),
                    new { area = CD.IDENTITY_AREA, id = user.Id, token });
                var encodedLink = HtmlEncoder.Default.Encode(link);

                await _emailSender.SendEmailAsync(
                    user.Email!,
                    "GymHub - Confirm your email",
                    $"Please confirm your GymHub account by clicking this link: <a href='{encodedLink}'>Confirm Email</a>");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send confirmation email to {Email}.", user.Email);
                return false;
            }
        }

        private string BuildAbsoluteLink(string action, object routeValues)
        {
            var path = Url.Action(action, "Account", routeValues)
                ?? throw new InvalidOperationException("Unable to generate an absolute link.");

            var baseUrl = _configuration["App:PublicBaseUrl"];
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                // Development fallback only; production requires App:PublicBaseUrl (see Program.cs).
                return $"{Request.Scheme}://{Request.Host}{path}";
            }

            return $"{baseUrl.TrimEnd('/')}{path}";
        }

        private void AddIdentityErrors(IdentityResult result)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
        }
    }
}
