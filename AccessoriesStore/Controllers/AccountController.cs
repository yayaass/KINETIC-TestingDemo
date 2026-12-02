using AccessoriesStore.Data.Services.Interfaces;
using AccessoriesStore.Models;
using AccessoriesStore.ViewModels.Account;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AccessoriesStore.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ICartService _cartService;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ICartService cartService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _cartService = cartService;
        }

        // ===================== Register =====================
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = new ApplicationUser();
            user.FullName = model.FullName;
            user.UserName = model.Email;
            user.Email = model.Email;

            var result = await _userManager.CreateAsync(user, model.Password);

            if (!result.Succeeded)
            {
                // Identity's own messages: "password too short", "email already taken"...
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }

                return View(model);
            }

            await _userManager.AddToRoleAsync(user, "Customer");
            await _signInManager.SignInAsync(user, isPersistent: false);

            // NEW: move the guest cart into the new account
            await MergeGuestCartAsync(user.Id);

            return RedirectToAction("Index", "Home");
        }

        // ===================== Login =====================
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            if (!ModelState.IsValid)
            {
                ViewData["ReturnUrl"] = returnUrl;
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                model.Email, model.Password, model.RememberMe, lockoutOnFailure: true);

            if (result.IsLockedOut)
            {
                ModelState.AddModelError("", "Too many wrong attempts. Please try again in a few minutes.");
                ViewData["ReturnUrl"] = returnUrl;
                return View(model);
            }

            if (!result.Succeeded)
            {
                ModelState.AddModelError("", "Invalid email or password.");
                ViewData["ReturnUrl"] = returnUrl;
                return View(model);
            }

            // move the guest cart into the account
            var loggedInUser = await _userManager.FindByEmailAsync(model.Email);
            await MergeGuestCartAsync(loggedInUser.Id);

            // go back to the page he wanted, but only if it's inside our site
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            // the admin goes straight to the dashboard
            if (await _userManager.IsInRoleAsync(loggedInUser, "Admin"))
            {
                return RedirectToAction("Index", "AdminDashboard");
            }

            return RedirectToAction("Index", "Home");
        }

        // ===================== Logout =====================
        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        // ===================== Access denied =====================
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // moves the guest cart (if any) into the account, then removes the guest cookie
        private async Task MergeGuestCartAsync(string userId)
        {
            var guestId = Request.Cookies["GuestCartId"];

            if (!string.IsNullOrEmpty(guestId))
            {
                await _cartService.MergeGuestCartAsync(userId, guestId);
                Response.Cookies.Delete("GuestCartId");
            }
        }
    }
}