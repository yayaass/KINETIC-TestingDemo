using AccessoriesStore.Models;

namespace AccessoriesStore.ViewModels.Cart
{
    public class CartViewModel
    {
        public List<CartItem> Items { get; set; }
        public decimal Subtotal { get; set; }
        public int TotalQuantity { get; set; }

        public List<Product> Recommended { get; set; }
    }
}
