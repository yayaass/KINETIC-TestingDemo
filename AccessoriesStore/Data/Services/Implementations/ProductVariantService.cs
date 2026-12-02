using AccessoriesStore.Data.Services.Interfaces;
using AccessoriesStore.Models;
using Microsoft.EntityFrameworkCore;

namespace AccessoriesStore.Data.Services.Implementations
{
    public class ProductVariantService : IProductVariantService
    {
        private readonly AppDbContext _context;

        public ProductVariantService(AppDbContext context)
        {
            _context = context;
        }



        public async Task<List<ProductVariant>> GetByProductIdAsync(int productId)
        {
            var variants = await _context.ProductVariants
        .AsNoTracking()
        .Where(v => v.ProductId == productId)
        .ToListAsync();

            return variants;
        }

        public async Task<ProductVariant> GetByIdAsync(int id)
        {
            var variant = await _context.ProductVariants.FindAsync(id);
            return variant;
        }

        public async Task AddAsync(ProductVariant variant)
        {
            await _context.ProductVariants.AddAsync(variant);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(ProductVariant variant)
        {
            _context.ProductVariants.Update(variant);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var variant = await _context.ProductVariants.FindAsync(id);

            if (variant != null)
            {
                _context.ProductVariants.Remove(variant);
                await _context.SaveChangesAsync();
            }
        }
    }
}
