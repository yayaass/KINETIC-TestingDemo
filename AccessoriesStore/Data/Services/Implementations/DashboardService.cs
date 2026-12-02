using AccessoriesStore.Data.Services.Interfaces;
using AccessoriesStore.Models;
using AccessoriesStore.ViewModels.Admin;
using Microsoft.EntityFrameworkCore;

namespace AccessoriesStore.Data.Services.Implementations
{
    public class DashboardService : IDashboardService
    {
        private readonly AppDbContext _context;

        public DashboardService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<DashboardViewModel> GetDashboardAsync()
        {
            var model = new DashboardViewModel();

            var now = DateTime.Now;
            var today = now.Date;
            var monthStart = new DateTime(now.Year, now.Month, 1);

            // cancelled orders are never counted as sales
            var validOrders = _context.Orders.Where(o => o.Status != OrderStatus.Cancelled);

            // ---------- today ----------
            model.TodayOrders = await validOrders.CountAsync(o => o.OrderDate >= today);
            model.TodaySales = await validOrders.Where(o => o.OrderDate >= today).SumAsync(o => o.Total);

            // ---------- this month ----------
            model.MonthOrders = await validOrders.CountAsync(o => o.OrderDate >= monthStart);
            model.MonthSales = await validOrders.Where(o => o.OrderDate >= monthStart).SumAsync(o => o.Total);
            model.MonthDeliveredSales = await _context.Orders
                .Where(o => o.Status == OrderStatus.Delivered && o.OrderDate >= monthStart)
                .SumAsync(o => o.Total);

            // ---------- needs attention ----------
            model.PendingOrders = await _context.Orders.CountAsync(o => o.Status == OrderStatus.Pending);
            model.PendingReviews = await _context.Reviews.CountAsync(r => !r.IsApproved);

            // ---------- low stock (active products only) ----------
            var lowStockVariants = await _context.ProductVariants
                .Include(v => v.Product)
                .Where(v => v.Product.IsActive && v.StockQuantity <= 3)
                .OrderBy(v => v.StockQuantity)
                .Take(10)
                .ToListAsync();

            model.LowStock = lowStockVariants.Select(v => new LowStockItem
            {
                ProductId = v.ProductId,
                ProductName = v.Product.Name,
                Option = BuildOptionLabel(v.Size, v.Color),
                Stock = v.StockQuantity
            }).ToList();

            // ---------- top 5 products by pieces sold ----------
            model.TopProducts = await _context.OrderItems
                .Where(oi => oi.Order.Status != OrderStatus.Cancelled)
                .GroupBy(oi => oi.ProductId)
                .Select(g => new TopProductItem
                {
                    ProductId = g.Key,
                    ProductName = g.Max(x => x.ProductName),
                    QuantitySold = g.Sum(x => x.Quantity),
                    Revenue = g.Sum(x => x.UnitPrice * x.Quantity)
                })
                .OrderByDescending(t => t.QuantitySold)
                .Take(5)
                .ToListAsync();

            // ---------- last 5 orders ----------
            model.RecentOrders = await _context.Orders
                .OrderByDescending(o => o.OrderDate)
                .Take(5)
                .ToListAsync();

            // ---------- NEW: sales curve (one point per day for the last 30 days) ----------
            var firstDay = today.AddDays(-29);

            var recentOrders = await validOrders
                .AsNoTracking()
                .Where(o => o.OrderDate >= firstDay)
                .Select(o => new { o.OrderDate, o.Total })
                .ToListAsync();

            model.SalesTrend = new List<DailySalesPoint>();

            for (int i = 0; i < 30; i++)
            {
                var day = firstDay.AddDays(i);

                var ordersOfDay = recentOrders.Where(o => o.OrderDate.Date == day).ToList();

                var point = new DailySalesPoint();
                point.Date = day;
                point.Orders = ordersOfDay.Count;
                point.Sales = ordersOfDay.Sum(o => o.Total);

                model.SalesTrend.Add(point);
            }

            return model;
        }

        private string BuildOptionLabel(string? size, string? color)
        {
            var label = string.Join(" / ", new[] { size, color }.Where(x => !string.IsNullOrWhiteSpace(x)));

            if (label == "")
            {
                label = "Standard";
            }

            return label;
        }
    }
}