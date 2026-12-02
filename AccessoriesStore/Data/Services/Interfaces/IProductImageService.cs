using AccessoriesStore.Models;

namespace AccessoriesStore.Data.Services.Interfaces
{
    public interface IProductImageService
    {
        Task<List<ProductImage>> GetByProductIdAsync(int productId);
        Task<ProductImage> GetByIdAsync(int id);
        Task AddAsync(ProductImage image);
        Task DeleteAsync(int id);
        Task SetMainAsync(int id);


    }
}
