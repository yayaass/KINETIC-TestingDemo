using AccessoriesStore.Models;

namespace AccessoriesStore.Tests
{
    // ready-made data for the email tests (no database needed)
    public static class TestData
    {
        public static Order MakeEmailOrder(OrderStatus status, string? userId, bool paid = false, decimal discount = 0)
        {
            var order = new Order();
            order.Id = 77;
            order.OrderDate = new DateTime(2026, 11, 1);
            order.Status = status;
            order.UserId = userId;
            order.ReceiverName = "Sara Ahmed";
            order.Phone = "01012345678";
            order.Email = "sara@test.com";
            order.Governorate = "Giza";
            order.City = "Dokki";
            order.AddressLine = "12 Nile Street";

            if (paid)
            {
                order.PaymentMethod = PaymentMethod.OnlinePayment;
                order.PaymentStatus = PaymentStatus.Paid;
            }
            else
            {
                order.PaymentMethod = PaymentMethod.CashOnDelivery;
                order.PaymentStatus = PaymentStatus.Unpaid;
            }

            order.Subtotal = 1000;
            order.ShippingFee = 50;
            order.DiscountAmount = discount;
            order.Total = 1050 - discount;

            var item = new OrderItem();
            item.ProductName = "Gold Chain";
            item.Quantity = 2;
            item.UnitPrice = 500;
            item.Size = "M";
            item.Color = "Gold";

            order.OrderItems = new List<OrderItem>();
            order.OrderItems.Add(item);

            return order;
        }
    }
}