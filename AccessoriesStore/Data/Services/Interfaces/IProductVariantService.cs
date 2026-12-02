using AccessoriesStore.Models;

namespace AccessoriesStore.Data.Services.Interfaces
{
    public interface IProductVariantService
    {
        Task<List<ProductVariant>> GetByProductIdAsync(int productId);
        Task<ProductVariant> GetByIdAsync(int id);
        Task AddAsync(ProductVariant variant);
        Task UpdateAsync(ProductVariant variant);
        Task DeleteAsync(int id);
    }
}
