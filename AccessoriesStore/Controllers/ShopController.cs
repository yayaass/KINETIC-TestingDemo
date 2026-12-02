using System.Security.Claims;
using AccessoriesStore.Data.Services.Interfaces;
using AccessoriesStore.ViewModels.Shop;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;

namespace AccessoriesStore.Controllers
{
    public class ShopController : Controller
    {
        private readonly IProductService _productService;
        private readonly ICategoryService _categoryService;
        private readonly IReviewService _reviewService;

        private const int PageSize = 8;

        public ShopController(
            IProductService productService,
            ICategoryService categoryService,
            IReviewService reviewService)
        {
            _productService = productService;
            _categoryService = categoryService;
            _reviewService = reviewService;
        }

        public async Task<IActionResult> Index(int? categoryId, string? search, string? sort, int page = 1)
        {
            if (page < 1)
            {
                page = 1;
            }

            var totalCount = await _productService.CountFilteredAsync(categoryId, search);
            var totalPages = (int)Math.Ceiling(totalCount / (double)PageSize);

            var viewModel = new ShopViewModel();
            viewModel.Products = await _productService.GetFilteredAsync(categoryId, search, sort, page, PageSize);
            viewModel.Categories = await _categoryService.GetAllAsync();
            viewModel.SelectedCategoryId = categoryId;
            viewModel.Search = search;
            viewModel.Sort = sort;
            viewModel.CurrentPage = page;
            viewModel.TotalPages = totalPages;
            viewModel.TotalCount = totalCount;

            return View(viewModel);
        }

        public async Task<IActionResult> Details(int id)
        {
            var product = await _productService.GetByIdAsync(id);

            if (product == null || !product.IsActive)
            {
                return NotFound();
            }

            var viewModel = new ProductDetailsViewModel();
            viewModel.Product = product;
            viewModel.Images = product.Images
                .OrderByDescending(i => i.IsMain)
                .ThenBy(i => i.DisplayOrder)
                .ToList();
            viewModel.LifestyleImages = product.Images
                .Where(i => i.IsLifestyle)
                .OrderBy(i => i.DisplayOrder)
                .ToList();
            viewModel.RelatedProducts = await _productService.GetRelatedAsync(product.Id, product.CategoryId, 4);

            // ---------- reviews ----------
            viewModel.Reviews = await _reviewService.GetApprovedByProductAsync(product.Id);

            if (viewModel.Reviews.Count > 0)
            {
                viewModel.AverageRating = viewModel.Reviews.Average(r => r.Rating);
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId == null)
            {
                viewModel.CanReview = false;
                viewModel.ReviewMessage = "Log in to write a review.";
            }
            else if (User.IsInRole("Admin"))
            {
                viewModel.CanReview = false;
                viewModel.ReviewMessage = null;
            }
            else
            {
                var reason = await _reviewService.GetReviewBlockReasonAsync(userId, product.Id);
                viewModel.CanReview = (reason == null);
                viewModel.ReviewMessage = reason;
            }

            return View(viewModel);
        }

        // live search: the box in the side menu calls this while the customer types
        [HttpGet]
        public async Task<IActionResult> Suggest(string? term)
        {
            var results = new List<object>();

            if (string.IsNullOrWhiteSpace(term) || term.Trim().Length < 2)
            {
                return Json(results);
            }

            var products = await _productService.GetFilteredAsync(null, term, null, 1, 6);

            foreach (var product in products)
            {
                string imageUrl = "";

                var mainImage = product.Images?.FirstOrDefault(i => i.IsMain);

                if (mainImage == null && product.Images != null)
                {
                    mainImage = product.Images.OrderBy(i => i.DisplayOrder).FirstOrDefault();
                }

                if (mainImage != null)
                {
                    imageUrl = Url.Content("~/images/products/" + mainImage.ImageUrl);
                }

                decimal currentPrice = product.SalePrice ?? product.Price;
                bool soldOut = product.Variants == null || product.Variants.Sum(v => v.StockQuantity) == 0;

                var item = new
                {
                    id = product.Id,
                    name = product.Name,
                    category = product.Category != null ? product.Category.Name : "",
                    price = currentPrice.ToString("#,##0.##", CultureInfo.InvariantCulture) + " EGP",
                    image = imageUrl,
                    url = Url.Action("Details", "Shop", new { id = product.Id }),
                    soldOut = soldOut
                };

                results.Add(item);
            }

            return Json(results);
        }
    }
}