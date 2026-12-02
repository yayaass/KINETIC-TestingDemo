using AccessoriesStore.Models;

namespace AccessoriesStore.ViewModels.Shop
{
    public class ProductDetailsViewModel
    {
        public Product Product { get; set; }
        public List<ProductImage> Images { get; set; }
        public List<ProductImage> LifestyleImages { get; set; }
        public List<Product> RelatedProducts { get; set; }

        public List<Review> Reviews { get; set; }
        public double AverageRating { get; set; }
        public bool CanReview { get; set; }
        public string? ReviewMessage { get; set; }
    }
}
