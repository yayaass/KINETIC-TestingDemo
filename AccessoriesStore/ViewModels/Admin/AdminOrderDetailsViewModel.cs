using AccessoriesStore.Models;

namespace AccessoriesStore.ViewModels.Admin
{
    public class AdminOrderDetailsViewModel
    {
        public Order Order { get; set; }
        public List<OrderStatus> NextStatuses { get; set; }
    }
}
