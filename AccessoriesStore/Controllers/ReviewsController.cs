using System.Security.Claims;
using AccessoriesStore.Data.Services.Interfaces;
using AccessoriesStore.ViewModels.Reviews;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AccessoriesStore.Controllers
{
    [Authorize]
    public class ReviewsController : Controller
    {
        private readonly IReviewService _reviewService;

        public ReviewsController(IReviewService reviewService)
        {
            _reviewService = reviewService;
        }

        [HttpPost]
        public async Task<IActionResult> Create(CreateReviewViewModel model)
        {
            var backToProduct = Url.Action("Details", "Shop", new { id = model.ProductId }) + "#reviews";

            if (!ModelState.IsValid)
            {
                var firstError = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .FirstOrDefault();

                TempData["ReviewError"] = firstError;
                return Redirect(backToProduct);
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var error = await _reviewService.AddAsync(userId!, model.ProductId, model.Rating, model.Comment);

            if (error != null)
            {
                TempData["ReviewError"] = error;
            }
            else
            {
                TempData["ReviewSuccess"] = "Thank you! Your review will appear after the admin approves it.";
            }

            return Redirect(backToProduct);
        }
    }
}