using AccessoriesStore.Models;

namespace AccessoriesStore.Data.Services.Interfaces
{
    public interface IOrderService
    {
        // returns an error message, or null when the order was placed (order.Id is filled)
        Task<string?> PlaceOrderAsync(Order order, string? userId, string? guestId, string? couponCode);
        Task<Order?> GetByIdAsync(int id);

        Task<List<Order>> GetUserOrdersAsync(string userId);

        Task<Order?> GetUserOrderByIdAsync(int id, string userId);

        Task<List<Order>> GetAllAsync(OrderStatus? status);
        Task<string?> ChangeStatusAsync(int id, OrderStatus newStatus);
        List<OrderStatus> GetNextStatuses(OrderStatus current);


    }
}
