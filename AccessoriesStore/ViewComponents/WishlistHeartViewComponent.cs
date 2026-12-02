using System.Security.Claims;
using AccessoriesStore.Data.Services.Interfaces;
using AccessoriesStore.ViewModels.Wishlist;
using Microsoft.AspNetCore.Mvc;

namespace AccessoriesStore.ViewComponents
{
    public class WishlistHeartViewComponent : ViewComponent
    {
        private readonly IWishlistService _wishlistService;

        public WishlistHeartViewComponent(IWishlistService wishlistService)
        {
            _wishlistService = wishlistService;
        }

        public async Task<IViewComponentResult> InvokeAsync(int productId)
        {
            if (UserClaimsPrincipal.IsInRole("Admin"))
            {
                return Content(string.Empty);
            }

            var userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);

            var isInWishlist = false;
            if (userId != null)
            {
                isInWishlist = await _wishlistService.IsInWishlistAsync(userId, productId);
            }

            var model = new WishlistHeartViewModel();
            model.ProductId = productId;
            model.IsInWishlist = isInWishlist;

            return View(model);
        }
    }
}