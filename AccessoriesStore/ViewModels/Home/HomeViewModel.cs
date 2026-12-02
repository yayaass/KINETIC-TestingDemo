using AccessoriesStore.Models;

namespace AccessoriesStore.ViewModels.Home
{
    public class HomeViewModel
    {
        public List<Category> Categories { get; set; }
        public List<Product> BestSellers { get; set; }
        public List<Product> NewArrivals { get; set; }

        public List<Product> AllProducts { get; set; }
    }
}
