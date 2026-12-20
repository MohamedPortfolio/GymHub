using GymHub.Repositories;
using GymHub.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using System.Security.Cryptography;
namespace GymHub.Areas.Identity
{
    [Area(CD.IDENTITY_AREA)]
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IEmailSender _emailSender;
        private readonly IRepository<Models.Customer> _customerRepository;
        private readonly IRepository<Cart> _cartRepository;
        private readonly IRepository<ApplicationUserOtp> _applicationUserOtpRepository;
        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<IdentityRole> roleManager,
            IEmailSender emailSender,
            IRepository<Models.Customer> customerRepository,
            IRepository<Cart> cartRepository,
            IRepository<ApplicationUserOtp> applicationUserOtpRepository)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _emailSender = emailSender;
            _customerRepository = customerRepository;
            _cartRepository = cartRepository;
            _applicationUserOtpRepository = applicationUserOtpRepository;
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(RegisterVM registerVM)
        {
            if (!ModelState.IsValid)
            {
                return View(registerVM);
            }
            var fullName = registerVM.FName + " " + registerVM.LName;
            var user = new ApplicationUser()
            {
                FullName = fullName,
                UserName = registerVM.UserName,
                Email = registerVM.Email,
                PhoneNumber = registerVM.Phone
            };
            var result = await _userManager.CreateAsync(user, registerVM.Password);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
                return View(registerVM);
            }
            // 1. إعطاء الدور بعد نجاح إنشاء الحساب
            await _userManager.AddToRoleAsync(user, CD.CUSTOMER);
            //اليوزر اللي بسجل دخول بتتسجل بياناته في جدول الكوستمر مباشرة
            var customer = new Models.Customer()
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
            //الكارت بتاخد الاي دي بتاع الكوستمر اللي سجل علشان اي حاجة تتضاف تنحفظ لبه
            await _cartRepository.AddAsync(new Cart { CustomerId = customer.Id });
            await _cartRepository.CommitAsync();

            // 4. إرسال إيميل التأكيد
            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var link = Url.Action(nameof(ConfirmEmail), "Account", new { area = "Identity", id = user.Id, token }, Request.Scheme);
            await _emailSender.SendEmailAsync(
                user.Email,
                "GymHub - Confirm your email",
                "Please Confirm your Account by clicking this link: " + $" <a href='{link}'>Confirm Email</a>"
                );
            TempData["Successful"] = "Account created! Please check your email to confirm.";
            return RedirectToAction("Login");
        }

        [HttpGet]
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
                TempData["Error"] = "Invalid User";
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
        public async Task<IActionResult> ResendEmailConfirmation(ResendEmailConfirmationVM resendEmailConfirmationVM)
        {
            if (!ModelState.IsValid)
            {
                return View(resendEmailConfirmationVM);
            }
            var user = await _userManager.FindByEmailAsync(resendEmailConfirmationVM.UserNameOrEmail) ??
               await _userManager.FindByNameAsync(resendEmailConfirmationVM.UserNameOrEmail);

            if (user == null)
            {
                TempData["Error"] = "If the account exists, an email has been sent.";
                return RedirectToAction(nameof(Login));
            }

            if (user.EmailConfirmed)
            {
                TempData["Successful"] = "Email Already Confirmed";
                return RedirectToAction(nameof(Login));
            }

            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var link = Url.Action(nameof(ConfirmEmail), "Account", new { area = "Identity", id = user.Id, token }, Request.Scheme);
            await _emailSender.SendEmailAsync(
                user.Email,
                "GymHub - Confirm your email",
                "Please Confirm your Account by clicking this link: " + $" <a href='{link}'>Confirm Email</a>"
                );
            TempData["Successful"] = "Confirmation email sent! Please check your email";
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginVM loginVM)
        {
            if (!ModelState.IsValid)
            {
                return View(loginVM);
            }
            var user = await _userManager.FindByEmailAsync(loginVM.UserNameOrEmail) ??
                await _userManager.FindByNameAsync(loginVM.UserNameOrEmail);
            if (user == null)
            {
                ModelState.AddModelError("", "Invalid UserName Or Email Or Password");
                return View(loginVM);
            }
            var result = await _signInManager.PasswordSignInAsync(user, loginVM.Password, loginVM.RememberMe, true);
            if (result.IsLockedOut)
            {
                ModelState.AddModelError("", "You are Locked Please Try again Later");
                return View(loginVM);
            }
            if (result.IsNotAllowed)
            {
                ModelState.AddModelError("", "Email Is Not Confirmed Yet");
                return View(loginVM);
            }
            if (!result.Succeeded)
            {
                ModelState.AddModelError("", "Invalid UserName Or Email Or Password");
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
        public async Task<IActionResult> ForgotPassword(ForgotPasswordVM forgotPasswordVM)
        {
            if (!ModelState.IsValid)
            {
                return View(forgotPasswordVM);
            }
            var user = await _userManager.FindByEmailAsync(forgotPasswordVM.UserNameOrEmail) ??
                       await _userManager.FindByNameAsync(forgotPasswordVM.UserNameOrEmail);
            if (user == null)
            {
                TempData["Error"] = "If the account exists, an email has been sent.";
                return RedirectToAction(nameof(Login));
            }
            var otp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            var applicationUserOtp = new ApplicationUserOtp(user.Id, otp);
            await _applicationUserOtpRepository.AddAsync(applicationUserOtp);
            await _applicationUserOtpRepository.CommitAsync();
            await _emailSender.SendEmailAsync(
                user.Email,
                "GymHub Reset password",
                $"<h3>Use This {otp} to Reset Your Password</h3>"

                );
            TempData["Successful"] = "Please check your email";
            return RedirectToAction(nameof(VerifyOtp), new { userId = user.Id });
        }
        [HttpGet]
        public IActionResult VerifyOtp(string userId)
        {
            return View(new VerifyOtpVM() { UserId = userId });
        }

        [HttpPost]
        public async Task<IActionResult> VerifyOtp(VerifyOtpVM verifyOtpVM)
        {
            if (!ModelState.IsValid)
            {
                ModelState.AddModelError("", "Invalid OTP");
                return View(verifyOtpVM);
            }
            var user = await _userManager.FindByIdAsync(verifyOtpVM.UserId);
            if (user == null)
            {
                TempData["Error"] = "Invalid User";
                return View(verifyOtpVM);
            }

            var applicationUserOtps = await _applicationUserOtpRepository.GetListAsync(a =>
                a.ApplicationUserId == user.Id &&
                a.IsValid &&
                a.ValidTo > DateTime.UtcNow
            );
            var applicationUserOtp = applicationUserOtps.OrderByDescending(a => a.CreatedAt).FirstOrDefault();
            if (applicationUserOtp == null || applicationUserOtp.OTP != verifyOtpVM.OTP)
            {

                ModelState.AddModelError("", "Invalid OTP / Expired");
                return View(verifyOtpVM);

            }
            applicationUserOtp.IsValid = false;
            await _applicationUserOtpRepository.CommitAsync();
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            TempData["Successful"] = "OTP verified successfully";
            return RedirectToAction(nameof(ResetPassword), new { userId = user.Id, token });
        }

        [HttpGet]
        public IActionResult ResetPassword(string userId, string token)
        {
            return View(new ResetPasswordVM() { UserId = userId, Token = token });
        }

        [HttpPost]
        public async Task<IActionResult> ResetPassword(ResetPasswordVM resetPasswordVM)
        {
            if (!ModelState.IsValid)
            {
                ModelState.AddModelError("", "Invalid ResetPassword");
                return View(resetPasswordVM);
            }
            var user = await _userManager.FindByIdAsync(resetPasswordVM.UserId);
            if (user == null)
            {
                TempData["Error"] = "Invalid User";
                return View(resetPasswordVM);
            }
            var result = await _userManager.ResetPasswordAsync(user, resetPasswordVM.Token, resetPasswordVM.NewPassword);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
                return View(resetPasswordVM);
            }
            TempData["Successful"] = "Password reset successfully";
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
