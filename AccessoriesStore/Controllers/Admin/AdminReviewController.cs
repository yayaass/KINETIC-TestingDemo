using AccessoriesStore.Data.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AccessoriesStore.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    public class AdminReviewController : Controller
    {
        private readonly IReviewService _reviewService;

        public AdminReviewController(IReviewService reviewService)
        {
            _reviewService = reviewService;
        }

        // only "pending", "approved" or "all" are allowed, anything else becomes "pending"
        private string CleanFilter(string? filter)
        {
            string value = (filter ?? "").Trim().ToLowerInvariant();

            if (value == "approved" || value == "all")
            {
                return value;
            }

            return "pending";
        }

        // filter: "pending" (default), "approved" or "all"
        public async Task<IActionResult> Index(string? filter)
        {
            string cleanFilter = CleanFilter(filter);

            var reviews = await _reviewService.GetAllAsync(cleanFilter);

            ViewBag.Filter = cleanFilter;
            return View(reviews);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id, string? filter)
        {
            await _reviewService.ApproveAsync(id);

            TempData["Success"] = "Review approved. It now shows on the product page.";
            return RedirectToAction("Index", new { filter = CleanFilter(filter) });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, string? filter)
        {
            await _reviewService.DeleteAsync(id);

            TempData["Success"] = "Review deleted.";
            return RedirectToAction("Index", new { filter = CleanFilter(filter) });
        }
    }
}