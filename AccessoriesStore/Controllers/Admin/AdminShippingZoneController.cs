using AccessoriesStore.Data.Services.Interfaces;
using AccessoriesStore.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AccessoriesStore.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    public class AdminShippingZoneController : Controller
    {
        private readonly IShippingZoneService _service;

        public AdminShippingZoneController(IShippingZoneService service)
        {
            _service = service;
        }

        // cleans the name and checks the numbers (used by Create and Edit)
        private void CheckZone(ShippingZone zone)
        {
            // no spaces around the name, so it sorts and displays correctly at checkout
            zone.Governorate = (zone.Governorate ?? "").Trim();

            if (zone.Fee < 0)
            {
                ModelState.AddModelError("Fee", "The fee can't be negative. Use 0 for free delivery.");
            }

            if (zone.EstimatedDeliveryDays < 1)
            {
                ModelState.AddModelError("EstimatedDeliveryDays", "The delivery time must be at least 1 day.");
            }
        }

        public async Task<IActionResult> Index()
        {
            var data = await _service.GetAllAsync();
            return View(data);
        }

        [HttpGet]
        public IActionResult Create()
        {
            // a new zone starts active, with a default delivery time
            var zone = new ShippingZone();
            zone.IsActive = true;
            zone.EstimatedDeliveryDays = 3;

            return View(zone);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ShippingZone zone)
        {
            CheckZone(zone);

            if (!ModelState.IsValid)
            {
                return View(zone);
            }

            try
            {
                await _service.AddAsync(zone);
            }
            catch (DbUpdateException)
            {
                // the unique index on Governorate rejected a duplicate name
                ModelState.AddModelError("Governorate", "This governorate already exists.");
                return View(zone);
            }

            TempData["Success"] = zone.Governorate + " added.";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var zone = await _service.GetByIdAsync(id);

            if (zone == null)
            {
                return NotFound();
            }

            return View(zone);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ShippingZone zone)
        {
            CheckZone(zone);

            if (!ModelState.IsValid)
            {
                return View(zone);
            }

            try
            {
                await _service.UpdateAsync(zone);
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError("Governorate", "This governorate already exists.");
                return View(zone);
            }

            TempData["Success"] = zone.Governorate + " updated.";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var zone = await _service.GetByIdAsync(id);

            if (zone == null)
            {
                return NotFound();
            }

            return View(zone);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                await _service.DeleteAsync(id);
                TempData["Success"] = "Governorate deleted.";
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "You can't delete this governorate because it is in use. Edit it and untick Active to stop delivering there instead.";
            }

            return RedirectToAction("Index");
        }
    }
}