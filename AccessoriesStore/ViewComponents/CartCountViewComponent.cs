using System.Security.Claims;
using AccessoriesStore.Data.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace AccessoriesStore.ViewComponents
{
    public class CartCountViewComponent : ViewComponent
    {
        private readonly ICartService _cartService;

        public CartCountViewComponent(ICartService cartService)
        {
            _cartService = cartService;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
            var guestId = Request.Cookies["GuestCartId"];

            var count = await _cartService.GetCountAsync(userId, guestId);

            return View(count);
        }
    }
}