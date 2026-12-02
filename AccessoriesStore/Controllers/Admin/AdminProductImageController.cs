using AccessoriesStore.Data.Services.Interfaces;
using AccessoriesStore.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AccessoriesStore.Helpers;

namespace AccessoriesStore.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    public class AdminProductImageController : Controller
    {
        private readonly IProductImageService _imageService;
        private readonly IProductService _productService;
        private readonly IWebHostEnvironment _environment;

        public AdminProductImageController(
            IProductImageService imageService,
            IProductService productService,
            IWebHostEnvironment environment)
        {
            _imageService = imageService;
            _productService = productService;
            _environment = environment;
        }

        public async Task<IActionResult> Index(int productId)
        {
            var product = await _productService.GetByIdAsync(productId);

            if (product == null)
            {
                return NotFound();
            }

            var images = await _imageService.GetByProductIdAsync(productId);

            ViewBag.Product = product;
            return View(images);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(40_000_000)]
        public async Task<IActionResult> Upload(int productId, List<IFormFile> files, bool isLifestyle)
        {
            var product = await _productService.GetByIdAsync(productId);

            if (product == null)
            {
                return NotFound();
            }

            // 1) keep only the files that really have content (an empty file input still sends an empty file)
            List<IFormFile> chosenFiles = new List<IFormFile>();

            if (files != null)
            {
                foreach (IFormFile file in files)
                {
                    if (file.Length > 0)
                    {
                        chosenFiles.Add(file);
                    }
                }
            }

            if (chosenFiles.Count == 0)
            {
                TempData["Error"] = "Please choose at least one photo to upload.";
                return RedirectToAction("Index", new { productId = productId });
            }

            // 2) check ALL files first (how many, size, type and the real content), so we never save half of them
            if (chosenFiles.Count > ImageFileChecker.MaxFilesPerUpload)
            {
                TempData["Error"] = "You can upload up to " + ImageFileChecker.MaxFilesPerUpload + " photos at a time.";
                return RedirectToAction("Index", new { productId = productId });
            }

            foreach (IFormFile file in chosenFiles)
            {
                string? problem;

                using (var checkStream = file.OpenReadStream())
                {
                    problem = ImageFileChecker.Check(file.FileName, file.Length, checkStream);
                }

                if (problem != null)
                {
                    TempData["Error"] = problem;
                    return RedirectToAction("Index", new { productId = productId });
                }
            }

            // 3) what the product already has, to decide the main photo and the order
            var existingImages = await _imageService.GetByProductIdAsync(productId);
            bool hasMain = existingImages.Any(i => i.IsMain);
            int nextOrder = existingImages.Any() ? existingImages.Max(i => i.DisplayOrder) + 1 : 1;

            // 4) the folder wwwroot/images/products (created if missing)
            var folderPath = Path.Combine(_environment.WebRootPath, "images", "products");
            Directory.CreateDirectory(folderPath);

            // 5) save every file and its database row
            foreach (IFormFile file in chosenFiles)
            {
                string extension = Path.GetExtension(file.FileName).ToLower();

                // a new unique name, so two uploads never overwrite each other
                string fileName = Guid.NewGuid().ToString() + extension;

                string fullPath = Path.Combine(folderPath, fileName);
                using (var stream = new FileStream(fullPath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                // save only the NAME in the database
                var image = new ProductImage();
                image.ProductId = productId;
                image.ImageUrl = fileName;
                image.IsLifestyle = isLifestyle;
                image.DisplayOrder = nextOrder;

                // the first normal photo of a product becomes its main photo
                if (!hasMain && !isLifestyle)
                {
                    image.IsMain = true;
                    hasMain = true;
                }
                else
                {
                    image.IsMain = false;
                }

                await _imageService.AddAsync(image);
                nextOrder++;
            }

            TempData["Success"] = chosenFiles.Count + " photo(s) uploaded.";
            return RedirectToAction("Index", new { productId = productId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetMain(int id, int productId)
        {
            await _imageService.SetMainAsync(id);

            TempData["Success"] = "Main photo updated.";
            return RedirectToAction("Index", new { productId = productId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, int productId)
        {
            var image = await _imageService.GetByIdAsync(id);

            if (image != null)
            {
                bool wasMain = image.IsMain;
                string fileName = Path.GetFileName(image.ImageUrl);

                // 1) delete the database row first (if this fails, the file stays safe on disk)
                await _imageService.DeleteAsync(id);

                // 2) then delete the real file (seeded photos may have no file, so we check first)
                var path = Path.Combine(_environment.WebRootPath, "images", "products", fileName);

                if (System.IO.File.Exists(path))
                {
                    System.IO.File.Delete(path);
                }

                // 3) if the main photo was deleted, the first normal photo left becomes the main one
                if (wasMain)
                {
                    var remaining = await _imageService.GetByProductIdAsync(productId);
                    var next = remaining.Where(i => !i.IsLifestyle).OrderBy(i => i.DisplayOrder).FirstOrDefault();

                    if (next != null)
                    {
                        await _imageService.SetMainAsync(next.Id);
                    }
                }

                TempData["Success"] = "Photo deleted.";
            }

            return RedirectToAction("Index", new { productId = productId });
        }
    }
}