using AccessoriesStore.Data.Services.Interfaces;
using AccessoriesStore.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AccessoriesStore.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    public class AdminProductController : Controller
    {
        private readonly IProductService _productService;
        private readonly ICategoryService _categoryService;

        public AdminProductController(IProductService productService, ICategoryService categoryService)
        {
            _productService = productService;
            _categoryService = categoryService;
        }

        // fills the category dropdown (we call it from 4 places, so it's one method)
        private async Task LoadCategories()
        {
            var categories = await _categoryService.GetAllAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name");
        }

        // a sale price must be lower than the normal price, otherwise the store shows a fake "Sale"
        private void CheckSalePrice(Product product)
        {
            if (product.SalePrice.HasValue && product.SalePrice.Value >= product.Price)
            {
                ModelState.AddModelError("SalePrice", "Sale price must be lower than the normal price.");
            }
        }

        public async Task<IActionResult> Index()
        {
            var data = await _productService.GetAllAsync();
            return View(data);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadCategories();

            // new products start as active so you don't create a hidden product by accident
            var product = new Product();
            product.IsActive = true;

            return View(product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Product product)
        {
            CheckSalePrice(product);

            if (!ModelState.IsValid)
            {
                // the dropdown is empty after a failed post, so we refill it
                await LoadCategories();
                return View(product);
            }

            product.CreatedAt = DateTime.Now;
            await _productService.AddAsync(product);

            TempData["Success"] = "Product added. Next: add at least one variant (with stock) and a photo.";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _productService.GetByIdAsync(id);

            if (product == null)
            {
                return NotFound();
            }

            await LoadCategories();
            return View(product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Product product)
        {
            CheckSalePrice(product);

            if (!ModelState.IsValid)
            {
                await LoadCategories();
                return View(product);
            }

            await _productService.UpdateAsync(product);

            TempData["Success"] = "Product updated.";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _productService.GetByIdAsync(id);

            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                await _productService.DeleteAsync(id);
                TempData["Success"] = "Product deleted.";
            }
            catch (DbUpdateException)
            {
                // Restrict rule: the product is inside an order, a cart, a wishlist or a review
                TempData["Error"] = "You can't delete this product because it is used in orders, carts or reviews. Edit it and untick Active to hide it instead.";
            }

            return RedirectToAction("Index");
        }
    }
}