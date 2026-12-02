using AccessoriesStore.Models;

namespace AccessoriesStore.ViewModels.Admin
{
    public class LowStockItem
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public string Option { get; set; }
        public int Stock { get; set; }
    }

    public class TopProductItem
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public int QuantitySold { get; set; }
        public decimal Revenue { get; set; }
    }

    public class DailySalesPoint
    {
        public DateTime Date { get; set; }
        public decimal Sales { get; set; }
        public int Orders { get; set; }
    }

    public class DashboardViewModel
    {
        public int TodayOrders { get; set; }
        public decimal TodaySales { get; set; }

        public int MonthOrders { get; set; }
        public decimal MonthSales { get; set; }
        public decimal MonthDeliveredSales { get; set; }

        public int PendingOrders { get; set; }
        public int PendingReviews { get; set; }

        public List<LowStockItem> LowStock { get; set; }
        public List<TopProductItem> TopProducts { get; set; }
        public List<Order> RecentOrders { get; set; }

        // one point per day for the last 30 days (the sales curve)
        public List<DailySalesPoint> SalesTrend { get; set; }
    }
}