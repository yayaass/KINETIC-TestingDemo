using System.Security.Claims;
using AccessoriesStore.Data.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AccessoriesStore.Controllers
{
    public class WishlistController : Controller
    {
        private readonly IWishlistService _wishlistService;

        public WishlistController(IWishlistService wishlistService)
        {
            _wishlistService = wishlistService;
        }

        [Authorize]
        public async Task<IActionResult> Index()
        {
            if (User.IsInRole("Admin"))
            {
                return RedirectToAction("Index", "Home");
            }
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var products = await _wishlistService.GetWishlistAsync(userId!);

            return View(products);
        }

        // not [Authorize]: a guest is sent to the login page and brought back afterwards
        [HttpPost]
        public async Task<IActionResult> Toggle(int productId, string? returnUrl)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId == null)
            {
                return RedirectToAction("Login", "Account", new { returnUrl = returnUrl });
            }

            if (User.IsInRole("Admin"))
            {
                return RedirectToAction("Index", "Home");
            }

            await _wishlistService.ToggleAsync(userId, productId);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction("Index");
        }
    }
}