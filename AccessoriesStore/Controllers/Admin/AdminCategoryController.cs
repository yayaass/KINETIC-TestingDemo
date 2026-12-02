using AccessoriesStore.Data.Services.Interfaces;
using AccessoriesStore.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AccessoriesStore.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    public class AdminCategoryController : Controller
    {
        private readonly ICategoryService _service;
        private readonly IWebHostEnvironment _environment;

        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long MaxPhotoSize = 5 * 1024 * 1024; // 5 MB

        public AdminCategoryController(ICategoryService service, IWebHostEnvironment environment)
        {
            _service = service;
            _environment = environment;
        }

        // cleans the name and rejects a name that another category already uses
        private async Task CheckName(Category category)
        {
            string newName = (category.Name ?? "").Trim();
            category.Name = newName;

            var allCategories = await _service.GetAllAsync();

            foreach (var other in allCategories)
            {
                // when we edit, the category must not be compared with itself
                if (other.Id == category.Id)
                {
                    continue;
                }

                string otherName = (other.Name ?? "").Trim();

                if (otherName.ToLower() == newName.ToLower())
                {
                    ModelState.AddModelError("Name", "A category with this name already exists.");
                    break;
                }
            }
        }

        // rejects a file that is not a photo, or is too big (no file chosen is fine)
        private void CheckPhoto(IFormFile? photo)
        {
            if (photo == null || photo.Length == 0)
            {
                return;
            }

            string extension = Path.GetExtension(photo.FileName).ToLowerInvariant();

            if (!AllowedExtensions.Contains(extension))
            {
                ModelState.AddModelError("", "Only JPG, PNG or WEBP photos are allowed.");
            }

            if (photo.Length > MaxPhotoSize)
            {
                ModelState.AddModelError("", "The photo is bigger than 5 MB.");
            }
        }

        // "Gold Chains" -> "gold-chains" (used to build a clean file name)
        private string MakeSlug(string text)
        {
            string lower = (text ?? "").ToLowerInvariant();
            List<char> chars = new List<char>();

            foreach (char c in lower)
            {
                if (char.IsLetterOrDigit(c) && c < 128)
                {
                    chars.Add(c);
                }
                else if (chars.Count > 0 && chars[chars.Count - 1] != '-')
                {
                    chars.Add('-');
                }
            }

            string slug = new string(chars.ToArray()).Trim('-');

            if (slug == "")
            {
                slug = "category";
            }

            return slug;
        }

        // saves the file into wwwroot/images/categories and returns ONLY the file name
        private async Task<string> SavePhoto(IFormFile photo, string categoryName)
        {
            string extension = Path.GetExtension(photo.FileName).ToLowerInvariant();

            // random part so two uploads never overwrite each other
            string fileName = MakeSlug(categoryName) + "-" + Guid.NewGuid().ToString("N").Substring(0, 8) + extension;

            string folder = Path.Combine(_environment.WebRootPath, "images", "categories");
            Directory.CreateDirectory(folder);

            string fullPath = Path.Combine(folder, fileName);

            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await photo.CopyToAsync(stream);
            }

            return fileName;
        }

        public async Task<IActionResult> Index()
        {
            var data = await _service.GetAllAsync();
            return View(data);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Category category, IFormFile? photo)
        {
            // the image is handled by the upload, so the text field is not validated
            ModelState.Remove("ImageUrl");

            await CheckName(category);
            CheckPhoto(photo);

            if (!ModelState.IsValid)
            {
                return View(category);
            }

            if (photo != null && photo.Length > 0)
            {
                category.ImageUrl = await SavePhoto(photo, category.Name);
            }
            else
            {
                category.ImageUrl = "";
            }

            await _service.AddAsync(category);

            TempData["Success"] = "Category added.";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var category = await _service.GetByIdAsync(id);

            if (category == null)
            {
                return NotFound();
            }

            return View(category);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Category category, IFormFile? photo)
        {
            ModelState.Remove("ImageUrl");

            await CheckName(category);
            CheckPhoto(photo);

            if (!ModelState.IsValid)
            {
                return View(category);
            }

            if (photo != null && photo.Length > 0)
            {
                // a new photo replaces the old one (the old file just stays on disk, it is harmless)
                category.ImageUrl = await SavePhoto(photo, category.Name);
            }
            else if (category.ImageUrl == null)
            {
                category.ImageUrl = "";
            }

            await _service.UpdateAsync(category);

            TempData["Success"] = "Category updated.";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var category = await _service.GetByIdAsync(id);

            if (category == null)
            {
                return NotFound();
            }

            return View(category);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                await _service.DeleteAsync(id);
                TempData["Success"] = "Category deleted.";
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "You can't delete this category because it still has products. Move or delete its products first.";
            }

            return RedirectToAction("Index");
        }
    }
}