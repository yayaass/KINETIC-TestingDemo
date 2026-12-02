using AccessoriesStore.Models;

namespace AccessoriesStore.ViewModels.Shop
{
    public class ShopViewModel
    {
        public List<Product> Products { get; set; }
        public List<Category> Categories { get; set; }

        // what the visitor chose (so the form can show it again)
        public int? SelectedCategoryId { get; set; }
        public string? Search { get; set; }
        public string? Sort { get; set; }

        // pagination
        public int CurrentPage { get; set; }
        public int TotalPages { get; set; }
        public int TotalCount { get; set; }
    }
}
