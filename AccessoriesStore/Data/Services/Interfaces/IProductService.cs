using AccessoriesStore.Models;

namespace AccessoriesStore.Data.Services.Interfaces
{
    public interface IProductService
    {
        Task<List<Product>> GetAllAsync();
        Task<Product> GetByIdAsync(int id);
        Task AddAsync(Product product);
        Task UpdateAsync(Product product);
        Task DeleteAsync(int id);

        Task<List<Product>> GetBestSellersAsync(int count);
        Task<List<Product>> GetNewArrivalsAsync(int count);

        Task<List<Product>> GetFilteredAsync(int? categoryId, string? search, string? sort, int page, int pageSize);
        Task<int> CountFilteredAsync(int? categoryId, string? search);

        Task<List<Product>> GetRelatedAsync(int productId, int categoryId, int count);

        Task<List<Product>> GetCartRecommendationsAsync(List<int> cartProductIds, List<int> cartCategoryIds, int count);
    }
}
