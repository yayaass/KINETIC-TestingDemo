using AccessoriesStore.Data.Services.Interfaces;
using AccessoriesStore.Models;
using AccessoriesStore.ViewModels.Home;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace AccessoriesStore.Controllers
{
    public class HomeController : Controller
    {
        private readonly ICategoryService _categoryService;
        private readonly IProductService _productService;

        public HomeController(ICategoryService categoryService, IProductService productService)
        {
            _categoryService = categoryService;
            _productService = productService;
        }

        public async Task<IActionResult> Index()
        {
            var viewModel = new HomeViewModel();
            viewModel.Categories = await _categoryService.GetAllAsync();
            viewModel.BestSellers = await _productService.GetBestSellersAsync(8);
            viewModel.NewArrivals = await _productService.GetNewArrivalsAsync(8);
            viewModel.AllProducts = await _productService.GetFilteredAsync(null, null, null, 1, 12);

            return View(viewModel);
        }
        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
