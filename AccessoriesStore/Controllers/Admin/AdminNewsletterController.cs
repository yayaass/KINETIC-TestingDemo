using AccessoriesStore.Data.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AccessoriesStore.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    public class AdminNewsletterController : Controller
    {
        private readonly INewsletterService _newsletterService;

        public AdminNewsletterController(INewsletterService newsletterService)
        {
            _newsletterService = newsletterService;
        }

        public async Task<IActionResult> Index()
        {
            var subscribers = await _newsletterService.GetAllAsync();
            return View(subscribers);
        }
    }
}