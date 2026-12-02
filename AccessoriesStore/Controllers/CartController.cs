using AccessoriesStore.Data.Services.Interfaces;
using AccessoriesStore.Filters;
using AccessoriesStore.ViewModels.Cart;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AccessoriesStore.Controllers
{
    public class CartController : Controller
    {
        private readonly ICartService _cartService;
        private readonly IProductService _productService;

        private const string GuestCookieName = "GuestCartId";

        public CartController(ICartService cartService, IProductService productService)
        {
            _cartService = cartService;
            _productService = productService;
        }
        // null when nobody is logged in
        private string? GetUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier);
        }

        private string? GetGuestId()
        {
            return Request.Cookies[GuestCookieName];
        }

        // a guest gets his cookie the first time he adds something
        private string CreateGuestCookie()
        {
            var guestId = Guid.NewGuid().ToString();

            var options = new CookieOptions();
            options.Expires = DateTimeOffset.Now.AddDays(30);
            options.HttpOnly = true;
            options.IsEssential = true;
            options.Secure = Request.IsHttps;
            options.SameSite = SameSiteMode.Lax;

            Response.Cookies.Append(GuestCookieName, guestId, options);
            return guestId;
        }
        public async Task<IActionResult> Index()
        {
            var items = await _cartService.GetCartAsync(GetUserId(), GetGuestId());

            var viewModel = new CartViewModel();
            viewModel.Items = items;
            viewModel.Subtotal = items.Sum(i => (i.Product.SalePrice ?? i.Product.Price) * i.Quantity);
            viewModel.TotalQuantity = items.Sum(i => i.Quantity);

            // products that go well with what is in the cart
            if (items.Count > 0)
            {
                var cartProductIds = items.Select(i => i.ProductId).Distinct().ToList();
                var cartCategoryIds = items.Select(i => i.Product.CategoryId).Distinct().ToList();

                viewModel.Recommended = await _productService.GetCartRecommendationsAsync(cartProductIds, cartCategoryIds, 8);
            }

            return View(viewModel);
        }

        [AdminCannotShop]
        [HttpPost]
        public async Task<IActionResult> Add(int productId, int variantId, int quantity = 1)
        {
            var userId = GetUserId();
            var guestId = GetGuestId();

            if (userId == null && string.IsNullOrEmpty(guestId))
            {
                guestId = CreateGuestCookie();
            }

            var error = await _cartService.AddAsync(userId, guestId, variantId, quantity);

            if (error != null)
            {
                TempData["Error"] = error;
                return RedirectToAction("Details", "Shop", new { id = productId });
            }

            return RedirectToAction("Index");
        }
        [HttpPost]
        public async Task<IActionResult> Update(int cartItemId, int quantity)
        {
            var error = await _cartService.UpdateQuantityAsync(GetUserId(), GetGuestId(), cartItemId, quantity);

            if (error != null)
            {
                TempData["Error"] = error;
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> Remove(int cartItemId)
        {
            await _cartService.RemoveAsync(GetUserId(), GetGuestId(), cartItemId);
            return RedirectToAction("Index");
        }
    }
}
