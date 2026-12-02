using AccessoriesStore.Data.Services.Interfaces;
using AccessoriesStore.Models;
using Microsoft.EntityFrameworkCore;

namespace AccessoriesStore.Data.Services.Implementations
{
    public class OrderService : IOrderService
    {
        private readonly AppDbContext _context;
        private readonly ICartService _cartService;
        private readonly ICouponService _couponService;

        public OrderService(AppDbContext context, ICartService cartService, ICouponService couponService)
        {
            _context = context;
            _cartService = cartService;
            _couponService = couponService;
        }

        public async Task<string?> PlaceOrderAsync(Order order, string? userId, string? guestId, string? couponCode)
        {
            var cartItems = await _cartService.GetCartAsync(userId, guestId);

            if (cartItems.Count == 0)
            {
                return "Your cart is empty.";
            }

            // ===================== 1) check every line + calculate the subtotal =====================
            decimal subtotal = 0;

            foreach (var item in cartItems)
            {
                if (!item.Product.IsActive)
                {
                    return item.Product.Name + " is no longer available. Please remove it from your cart.";
                }

                if (item.Quantity > item.ProductVariant.StockQuantity)
                {
                    return "Not enough stock for " + item.Product.Name + " (only " + item.ProductVariant.StockQuantity + " left).";
                }

                var price = item.Product.SalePrice ?? item.Product.Price;
                subtotal = subtotal + (price * item.Quantity);
            }

            // ===================== 2) shipping fee from the governorate =====================
            var zone = await _context.ShippingZones
                .FirstOrDefaultAsync(z => z.Governorate == order.Governorate && z.IsActive);

            if (zone == null)
            {
                return "We don't deliver to this governorate yet.";
            }

            // ===================== 3) coupon (optional) =====================
            decimal discount = 0;

            if (!string.IsNullOrWhiteSpace(couponCode))
            {
                var coupon = await _couponService.GetByCodeAsync(couponCode);
                var couponError = _couponService.Validate(coupon, subtotal);

                if (couponError != null)
                {
                    return couponError;
                }

                discount = _couponService.CalculateDiscount(coupon!, subtotal);
                order.CouponId = coupon!.Id;
                coupon.TimesUsed = coupon.TimesUsed + 1;
            }

            // ===================== 4) fill the order =====================
            order.UserId = userId;
            order.OrderDate = DateTime.Now;
            order.Status = OrderStatus.Pending;
            order.Subtotal = subtotal;
            order.ShippingFee = zone.Fee;
            order.DiscountAmount = discount;
            order.Total = subtotal + zone.Fee - discount;
            order.OrderItems = new List<OrderItem>();

            foreach (var item in cartItems)
            {
                var orderItem = new OrderItem();
                orderItem.ProductId = item.ProductId;
                orderItem.ProductVariantId = item.ProductVariantId;
                orderItem.Quantity = item.Quantity;
                orderItem.UnitPrice = item.Product.SalePrice ?? item.Product.Price;
                orderItem.ProductName = item.Product.Name;
                orderItem.Size = item.ProductVariant.Size;
                orderItem.Color = item.ProductVariant.Color;

                order.OrderItems.Add(orderItem);

                // reduce the stock
                item.ProductVariant.StockQuantity = item.ProductVariant.StockQuantity - item.Quantity;
            }

            // ===================== 5) save everything at once =====================
            await _context.Orders.AddAsync(order);
            _context.CartItems.RemoveRange(cartItems);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                Console.WriteLine(ex.InnerException?.Message);
                throw;
            }

            return null;
        }

        public async Task<Order?> GetByIdAsync(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == id);

            return order;
        }


        public async Task<List<Order>> GetUserOrdersAsync(string userId)
        {
            var orders = await _context.Orders
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return orders;
        }

        public async Task<Order?> GetUserOrderByIdAsync(int id, string userId)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == id && o.UserId == userId);

            return order;
        }
        public async Task<List<Order>> GetAllAsync(OrderStatus? status)
        {
            var query = _context.Orders.Include(o => o.OrderItems).AsQueryable();

            if (status.HasValue)
            {
                query = query.Where(o => o.Status == status.Value);
            }

            var orders = await query.OrderByDescending(o => o.OrderDate).ToListAsync();
            return orders;
        }


        // the allowed moves from each status (the page and the server both use this list)
        public List<OrderStatus> GetNextStatuses(OrderStatus current)
        {
            var next = new List<OrderStatus>();

            switch (current)
            {
                case OrderStatus.Pending:
                    next.Add(OrderStatus.Confirmed);
                    next.Add(OrderStatus.Cancelled);
                    break;
                case OrderStatus.Confirmed:
                    next.Add(OrderStatus.Shipped);
                    next.Add(OrderStatus.Cancelled);
                    break;
                case OrderStatus.Shipped:
                    next.Add(OrderStatus.Delivered);
                    break;
            }

            return next;
        }

        public async Task<string?> ChangeStatusAsync(int id, OrderStatus newStatus)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return "Order not found.";
            }

            var allowed = GetNextStatuses(order.Status);

            if (!allowed.Contains(newStatus))
            {
                return "You can't change an order from " + order.Status + " to " + newStatus + ".";
            }

            if (newStatus == OrderStatus.Cancelled)
            {
                // give the stock back
                foreach (var item in order.OrderItems)
                {
                    var variant = await _context.ProductVariants.FindAsync(item.ProductVariantId);

                    if (variant != null)
                    {
                        variant.StockQuantity = variant.StockQuantity + item.Quantity;
                    }
                }

                // give the coupon use back
                if (order.CouponId.HasValue)
                {
                    var coupon = await _context.Coupons.FindAsync(order.CouponId.Value);

                    if (coupon != null && coupon.TimesUsed > 0)
                    {
                        coupon.TimesUsed = coupon.TimesUsed - 1;
                    }
                }
            }

            order.Status = newStatus;
            await _context.SaveChangesAsync();

            return null;
        }

    }
}
