using AccessoriesStore.Data.Services.Interfaces;
using AccessoriesStore.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AccessoriesStore.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    public class AdminProductVariantController : Controller
    {
        private readonly IProductVariantService _variantService;
        private readonly IProductService _productService;

        public AdminProductVariantController(IProductVariantService variantService, IProductService productService)
        {
            _variantService = variantService;
            _productService = productService;
        }

        // puts the product name in the ViewBag, so every page can show "Variants of: Gold Signet Ring"
        private async Task LoadProductName(int productId)
        {
            var product = await _productService.GetByIdAsync(productId);
            ViewBag.ProductName = product != null ? product.Name : "";
        }

        // true if the same product already has an option with the same size and color
        private async Task<bool> IsDuplicate(ProductVariant variant)
        {
            var existing = await _variantService.GetByProductIdAsync(variant.ProductId);

            string newSize = (variant.Size ?? "").Trim().ToLower();
            string newColor = (variant.Color ?? "").Trim().ToLower();

            foreach (var other in existing)
            {
                // when we edit, the variant must not be compared with itself
                if (other.Id == variant.Id)
                {
                    continue;
                }

                string otherSize = (other.Size ?? "").Trim().ToLower();
                string otherColor = (other.Color ?? "").Trim().ToLower();

                if (otherSize == newSize && otherColor == newColor)
                {
                    return true;
                }
            }

            return false;
        }

        // cleans the text and adds errors to ModelState (used by Create and Edit)
        private async Task CheckVariant(ProductVariant variant)
        {
            // empty or spaces only becomes null, so the store shows "Standard" correctly
            if (string.IsNullOrWhiteSpace(variant.Size))
            {
                variant.Size = null;
            }
            else
            {
                variant.Size = variant.Size.Trim();
            }

            if (string.IsNullOrWhiteSpace(variant.Color))
            {
                variant.Color = null;
            }
            else
            {
                variant.Color = variant.Color.Trim();
            }

            if (variant.StockQuantity < 0)
            {
                ModelState.AddModelError("StockQuantity", "Stock can't be negative.");
            }

            bool duplicate = await IsDuplicate(variant);

            if (duplicate)
            {
                ModelState.AddModelError("", "This product already has an option with the same size and color. Edit that one instead.");
            }
        }

        public async Task<IActionResult> Index(int productId)
        {
            var product = await _productService.GetByIdAsync(productId);

            if (product == null)
            {
                return NotFound();
            }

            var variants = await _variantService.GetByProductIdAsync(productId);

            ViewBag.ProductId = productId;
            ViewBag.ProductName = product.Name;
            return View(variants);
        }

        [HttpGet]
        public async Task<IActionResult> Create(int productId)
        {
            var product = await _productService.GetByIdAsync(productId);

            if (product == null)
            {
                return NotFound();
            }

            // the new variant already knows which product it belongs to
            var variant = new ProductVariant();
            variant.ProductId = productId;

            ViewBag.ProductName = product.Name;
            return View(variant);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductVariant variant)
        {
            await CheckVariant(variant);

            if (!ModelState.IsValid)
            {
                await LoadProductName(variant.ProductId);
                return View(variant);
            }

            await _variantService.AddAsync(variant);

            TempData["Success"] = "Option added.";
            return RedirectToAction("Index", new { productId = variant.ProductId });
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var variant = await _variantService.GetByIdAsync(id);

            if (variant == null)
            {
                return NotFound();
            }

            await LoadProductName(variant.ProductId);
            return View(variant);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ProductVariant variant)
        {
            await CheckVariant(variant);

            if (!ModelState.IsValid)
            {
                await LoadProductName(variant.ProductId);
                return View(variant);
            }

            await _variantService.UpdateAsync(variant);

            TempData["Success"] = "Option updated.";
            return RedirectToAction("Index", new { productId = variant.ProductId });
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var variant = await _variantService.GetByIdAsync(id);

            if (variant == null)
            {
                return NotFound();
            }

            await LoadProductName(variant.ProductId);
            return View(variant);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id, int productId)
        {
            try
            {
                await _variantService.DeleteAsync(id);
                TempData["Success"] = "Option deleted.";
            }
            catch (DbUpdateException)
            {
                // Restrict rule: the variant is inside a cart or an old order
                TempData["Error"] = "You can't delete this option because it is used in carts or orders. Set its stock to 0 instead.";
            }

            return RedirectToAction("Index", new { productId = productId });
        }
    }
}