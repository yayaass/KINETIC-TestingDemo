using AccessoriesStore.Data.Services.Interfaces;
using AccessoriesStore.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AccessoriesStore.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    public class AdminCouponController : Controller
    {
        private readonly ICouponService _service;

        public AdminCouponController(ICouponService service)
        {
            _service = service;
        }

        // one place decides the status, the list and the filter both use it
        private string GetStatus(Coupon coupon)
        {
            if (!coupon.IsActive)
            {
                return "Turned off";
            }

            if (coupon.ExpiryDate.Date < DateTime.Now.Date)
            {
                return "Expired";
            }

            if (coupon.TimesUsed >= coupon.UsageLimit)
            {
                return "Used up";
            }

            return "Active";
        }

        // cleans the code and checks every rule (used by Create and Edit)
        private void CheckCoupon(Coupon coupon, bool isNew)
        {
            // clean the code first: no spaces around it, always capital letters
            coupon.Code = (coupon.Code ?? "").Trim().ToUpperInvariant();

            if (coupon.Code != "")
            {
                foreach (char c in coupon.Code)
                {
                    bool allowed = (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-' || c == '_';

                    if (!allowed)
                    {
                        ModelState.AddModelError("Code", "The code can only have letters, numbers, - and _ (no spaces).");
                        break;
                    }
                }
            }

            if (coupon.DiscountValue <= 0)
            {
                ModelState.AddModelError("DiscountValue", "The discount must be more than 0.");
            }

            // a percentage discount can't be more than 100%
            if (coupon.IsPercentage && coupon.DiscountValue > 100)
            {
                ModelState.AddModelError("DiscountValue", "A percentage discount can't be more than 100.");
            }

            if (coupon.MinimumOrderAmount < 0)
            {
                ModelState.AddModelError("MinimumOrderAmount", "The minimum order can't be negative.");
            }

            if (coupon.UsageLimit < 1)
            {
                ModelState.AddModelError("UsageLimit", "The usage limit must be at least 1.");
            }

            // a new coupon must not start already expired (on Edit it is allowed, it is a way to end a coupon)
            if (isNew && coupon.ExpiryDate.Date < DateTime.Now.Date)
            {
                ModelState.AddModelError("ExpiryDate", "The expiry date must be today or later.");
            }
        }

        public async Task<IActionResult> Index(string? status, string? search)
        {
            var allCoupons = await _service.GetAllAsync();

            // newest first, so the latest welcome coupons are at the top
            var ordered = allCoupons.OrderByDescending(c => c.Id).ToList();

            string filter = (status ?? "").Trim().ToLowerInvariant();
            string cleanSearch = (search ?? "").Trim().ToUpperInvariant();

            Dictionary<int, string> statuses = new Dictionary<int, string>();
            List<Coupon> shown = new List<Coupon>();

            foreach (var coupon in ordered)
            {
                string couponStatus = GetStatus(coupon);
                statuses[coupon.Id] = couponStatus;

                if (filter == "active" && couponStatus != "Active")
                {
                    continue;
                }

                if (filter == "ended" && couponStatus == "Active")
                {
                    continue;
                }

                if (cleanSearch != "" && !coupon.Code.ToUpperInvariant().Contains(cleanSearch))
                {
                    continue;
                }

                shown.Add(coupon);
            }

            ViewBag.Statuses = statuses;
            ViewBag.Filter = filter;
            ViewBag.Search = search;
            ViewBag.TotalCount = ordered.Count;

            return View(shown);
        }

        [HttpGet]
        public IActionResult Create()
        {
            // sensible starting values for a new coupon
            var coupon = new Coupon();
            coupon.IsActive = true;
            coupon.IsPercentage = true;
            coupon.UsageLimit = 100;
            coupon.ExpiryDate = DateTime.Now.AddMonths(1);

            return View(coupon);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Coupon coupon)
        {
            CheckCoupon(coupon, true);

            if (!ModelState.IsValid)
            {
                return View(coupon);
            }

            coupon.TimesUsed = 0;

            try
            {
                await _service.AddAsync(coupon);
            }
            catch (DbUpdateException)
            {
                // the unique index on Code rejected a duplicate
                ModelState.AddModelError("Code", "This coupon code already exists.");
                return View(coupon);
            }

            TempData["Success"] = "Coupon " + coupon.Code + " added.";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var coupon = await _service.GetByIdAsync(id);

            if (coupon == null)
            {
                return NotFound();
            }

            return View(coupon);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Coupon coupon)
        {
            CheckCoupon(coupon, false);

            if (!ModelState.IsValid)
            {
                return View(coupon);
            }

            try
            {
                await _service.UpdateAsync(coupon);
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError("Code", "This coupon code already exists.");
                return View(coupon);
            }

            TempData["Success"] = "Coupon " + coupon.Code + " updated.";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var coupon = await _service.GetByIdAsync(id);

            if (coupon == null)
            {
                return NotFound();
            }

            return View(coupon);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                await _service.DeleteAsync(id);
                TempData["Success"] = "Coupon deleted.";
            }
            catch (DbUpdateException)
            {
                // Restrict rule: an order already used this coupon
                TempData["Error"] = "You can't delete a coupon that was used in orders. Turn it off (uncheck Active) instead.";
            }

            return RedirectToAction("Index");
        }
    }
}