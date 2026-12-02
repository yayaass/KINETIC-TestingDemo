using AccessoriesStore.Data.Services.Interfaces;
using AccessoriesStore.Models;
using Microsoft.EntityFrameworkCore;

namespace AccessoriesStore.Data.Services.Implementations
{
    public class ProductImageService : IProductImageService
    {
        private readonly AppDbContext _context;

        public ProductImageService(AppDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(ProductImage image) //Check if the product already has images
        {
            var hasImages = await _context.ProductImages
         .AnyAsync(i => i.ProductId == image.ProductId);

            var count = await _context.ProductImages //Count the images
        .CountAsync(i => i.ProductId == image.ProductId);

            //The first image is Main = true. All later images are Main = false.       
            image.IsMain = !hasImages;

            image.DisplayOrder = count + 1; // increase order of images

            await _context.ProductImages.AddAsync(image);
            await _context.SaveChangesAsync();

        }

        public async Task DeleteAsync(int id)
        {
            var image = await _context.ProductImages.FindAsync(id);

            if (image != null)
            {
                var productId = image.ProductId;
                var wasMain = image.IsMain;

                _context.ProductImages.Remove(image);
                await _context.SaveChangesAsync();

                if (wasMain)
                {
                    var firstImage = await _context.ProductImages
                        .Where(i => i.ProductId == productId)
                        .OrderBy(i => i.DisplayOrder)
                        .FirstOrDefaultAsync();

                    if (firstImage != null)
                    {
                        firstImage.IsMain = true;
                        await _context.SaveChangesAsync();
                    }
                }
            }


        }

        public async Task<ProductImage> GetByIdAsync(int id)
        {
           var image  = await _context.ProductImages.FindAsync(id);
            return image;
        }

        public async Task<List<ProductImage>> GetByProductIdAsync(int productId)
        {
            var images = await _context.ProductImages
                .Where(i => i.ProductId == productId)
                .OrderBy(i => i.DisplayOrder)
                .ToListAsync();

            return images;
        }

        public async Task SetMainAsync(int id)
        {
            var image = await _context.ProductImages.FindAsync(id);

            if (image == null)
            {
                return;
            }

            var allImages = await _context.ProductImages
                .Where(i => i.ProductId == image.ProductId)
                .ToListAsync();

            foreach (var item in allImages)
            {
                item.IsMain = (item.Id == id);
            }

            await _context.SaveChangesAsync();
        }
    }
}
