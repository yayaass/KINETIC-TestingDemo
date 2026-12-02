using AccessoriesStore.Data.Services.Interfaces;
using AccessoriesStore.Models;
using Microsoft.EntityFrameworkCore;

namespace AccessoriesStore.Data.Services.Implementations
{
    public class ProductService : IProductService
    {
        private readonly AppDbContext _context;

        public ProductService(AppDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(Product product)
        {
          await _context.Products.AddAsync(product);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
           var product = await _context.Products.FindAsync(id);
            if (product != null) {
                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
            
            }
        }

        public async Task<List<Product>> GetAllAsync()
        {
            var data = await _context.Products
                 .Include(p => p.Category)
                 .Include(p => p.Variants)
                 .Include(p => p.Images)
                 .ToListAsync();

            return data;
        }

        public async Task<Product> GetByIdAsync(int id)
        {
            // FirstOrDefaultAsync (not FindAsync) because FindAsync can't be combined with Include
            var product = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Images)
                .Include(p => p.Variants)
                .FirstOrDefaultAsync(p => p.Id == id);

            return product;

        }

        public async Task UpdateAsync(Product product)
        {
            _context.Products.Update(product);

            // the edit form does not send the date the product was created, so we never overwrite it
            _context.Entry(product).Property(p => p.CreatedAt).IsModified = false;

            await _context.SaveChangesAsync();
        }

        public async Task<List<Product>> GetBestSellersAsync(int count)
        {
            // the total quantity sold for each product (cancelled orders do not count)
            var soldList = await _context.Orders
                .Where(o => o.Status != OrderStatus.Cancelled)
                .SelectMany(o => o.OrderItems)
                .GroupBy(i => i.ProductId)
                .Select(g => new { ProductId = g.Key, Total = g.Sum(i => i.Quantity) })
                .OrderByDescending(x => x.Total)
                .ToListAsync();

            var ids = soldList.Select(x => x.ProductId).ToList();

            var products = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Images)
                .Include(p => p.Variants)
                .Where(p => p.IsActive && ids.Contains(p.Id))
                .ToListAsync();

            // keep the order of the most sold first, and stop at the wanted count
            var result = new List<Product>();

            foreach (var sold in soldList)
            {
                var product = products.FirstOrDefault(p => p.Id == sold.ProductId);

                if (product != null)
                {
                    result.Add(product);

                    if (result.Count == count)
                    {
                        break;
                    }
                }
            }

            return result;
        }

        public async Task<List<Product>> GetNewArrivalsAsync(int count)
        {
            // new = added in the last 30 days
            var since = DateTime.Now.AddDays(-30);

            var data = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Images)
                .Include(p => p.Variants)
                .Where(p => p.IsActive && p.CreatedAt >= since)
                .OrderByDescending(p => p.CreatedAt)
                .Take(count)
                .ToListAsync();

            return data;
        }
        // one place for the filter rules, used by both methods below
        private IQueryable<Product> BuildFilter(int? categoryId, string? search)
        {
            var query = _context.Products.Where(p => p.IsActive);

            if (categoryId.HasValue)
            {
                query = query.Where(p => p.CategoryId == categoryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(p => p.Name.Contains(term));
            }

            return query;
        }

        public async Task<List<Product>> GetFilteredAsync(int? categoryId, string? search, string? sort, int page, int pageSize)
        {
            var query = BuildFilter(categoryId, search);

            switch (sort)
            {
                case "price_asc":
                    query = query.OrderBy(p => p.SalePrice ?? p.Price);
                    break;
                case "price_desc":
                    query = query.OrderByDescending(p => p.SalePrice ?? p.Price);
                    break;
                case "name":
                    query = query.OrderBy(p => p.Name);
                    break;
                default:
                    query = query.OrderByDescending(p => p.CreatedAt);
                    break;
            }

            var data = await query
                .Include(p => p.Category)
                .Include(p => p.Images)
                .Include(p => p.Variants)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return data;
        }

        public async Task<int> CountFilteredAsync(int? categoryId, string? search)
        {
            var count = await BuildFilter(categoryId, search).CountAsync();
            return count;
        }

        public async Task<List<Product>> GetRelatedAsync(int productId, int categoryId, int count)
        {
            // active products that are in stock, without the product we are looking at
            var candidates = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Images)
                .Include(p => p.Variants)
                .Where(p => p.IsActive
                         && p.Id != productId
                         && p.Variants.Any(v => v.StockQuantity > 0))
                .ToListAsync();

            // how many of each product were sold (cancelled orders do not count)
            var soldList = await _context.Orders
                .Where(o => o.Status != OrderStatus.Cancelled)
                .SelectMany(o => o.OrderItems)
                .GroupBy(i => i.ProductId)
                .Select(g => new { ProductId = g.Key, Total = g.Sum(i => i.Quantity) })
                .ToListAsync();

            var soldById = new Dictionary<int, int>();

            foreach (var sold in soldList)
            {
                soldById[sold.ProductId] = sold.Total;
            }

            // split into the same category and the other categories
            var sameCategory = new List<Product>();
            var otherCategories = new List<Product>();

            foreach (var product in candidates)
            {
                if (product.CategoryId == categoryId)
                {
                    sameCategory.Add(product);
                }
                else
                {
                    otherCategories.Add(product);
                }
            }

            // most sold first, then newest
            sameCategory = sameCategory
                .OrderByDescending(p => soldById.ContainsKey(p.Id) ? soldById[p.Id] : 0)
                .ThenByDescending(p => p.CreatedAt)
                .ToList();

            otherCategories = otherCategories
                .OrderByDescending(p => soldById.ContainsKey(p.Id) ? soldById[p.Id] : 0)
                .ThenByDescending(p => p.CreatedAt)
                .ToList();

            // the mix: half from the same category, half from the other categories
            int sameWanted = count / 2;
            int otherWanted = count - sameWanted;

            var result = new List<Product>();
            result.AddRange(sameCategory.Take(sameWanted));
            result.AddRange(otherCategories.Take(otherWanted));

            // if one group was short, fill the empty places from what is left
            if (result.Count < count)
            {
                var leftovers = new List<Product>();
                leftovers.AddRange(sameCategory.Skip(sameWanted));
                leftovers.AddRange(otherCategories.Skip(otherWanted));

                foreach (var product in leftovers)
                {
                    if (result.Count >= count)
                    {
                        break;
                    }

                    result.Add(product);
                }
            }

            return result;
        }

        public async Task<List<Product>> GetCartRecommendationsAsync(List<int> cartProductIds, List<int> cartCategoryIds, int count)
        {
            // active products that are in stock and not already in the cart
            var candidates = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Images)
                .Include(p => p.Variants)
                .Where(p => p.IsActive
                         && !cartProductIds.Contains(p.Id)
                         && p.Variants.Any(v => v.StockQuantity > 0))
                .ToListAsync();

            // how many of each product were sold (cancelled orders do not count)
            var soldList = await _context.Orders
                .Where(o => o.Status != OrderStatus.Cancelled)
                .SelectMany(o => o.OrderItems)
                .GroupBy(i => i.ProductId)
                .Select(g => new { ProductId = g.Key, Total = g.Sum(i => i.Quantity) })
                .ToListAsync();

            var soldById = new Dictionary<int, int>();

            foreach (var sold in soldList)
            {
                soldById[sold.ProductId] = sold.Total;
            }

            // split: other categories (pairs well) and the same categories
            var otherCategories = new List<Product>();
            var sameCategories = new List<Product>();

            foreach (var product in candidates)
            {
                if (cartCategoryIds.Contains(product.CategoryId))
                {
                    sameCategories.Add(product);
                }
                else
                {
                    otherCategories.Add(product);
                }
            }

            // most sold first, then newest
            otherCategories = otherCategories
                .OrderByDescending(p => soldById.ContainsKey(p.Id) ? soldById[p.Id] : 0)
                .ThenByDescending(p => p.CreatedAt)
                .ToList();

            sameCategories = sameCategories
                .OrderByDescending(p => soldById.ContainsKey(p.Id) ? soldById[p.Id] : 0)
                .ThenByDescending(p => p.CreatedAt)
                .ToList();

            var result = new List<Product>();
            result.AddRange(otherCategories);
            result.AddRange(sameCategories);
           

            return result.Take(count).ToList();
        }

    }
    }
