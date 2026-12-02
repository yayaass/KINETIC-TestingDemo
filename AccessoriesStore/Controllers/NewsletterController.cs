using AccessoriesStore.Data.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace AccessoriesStore.Controllers
{
    public class NewsletterController : Controller
    {
        private readonly INewsletterService _newsletterService;

        public NewsletterController(INewsletterService newsletterService)
        {
            _newsletterService = newsletterService;
        }

        // answers with JSON (data), not with a page, because the popup calls it with fetch
        [HttpPost]
        public async Task<IActionResult> Subscribe(string? email)
        {
            var result = await _newsletterService.SubscribeAsync(email ?? "");

            return Json(new { success = result.Success, message = result.Message });
        }
    }
}