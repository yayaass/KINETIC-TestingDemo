using AccessoriesStore.Data.Services.Implementations;
using AccessoriesStore.Models;
using Xunit;

namespace AccessoriesStore.Tests
{
    // the first email: "we received your order"
    public class OrderEmailBuilderTests
    {
        [Fact]
        public void The_Email_Says_Order_Received_And_Not_Confirmed()
        {
            var html = OrderEmailBuilder.Build(TestData.MakeEmailOrder(OrderStatus.Pending, null));

            Assert.Contains("Order received", html);
            Assert.DoesNotContain("Order confirmed", html);
        }

        [Fact]
        public void A_Guest_Is_Not_Told_To_Use_My_Orders()
        {
            var html = OrderEmailBuilder.Build(TestData.MakeEmailOrder(OrderStatus.Pending, null));

            Assert.DoesNotContain("My Orders", html);
            Assert.Contains("We will email you when your order is confirmed, shipped and delivered.", html);
        }

        [Fact]
        public void A_Logged_In_Customer_Is_Told_To_Use_My_Orders()
        {
            var html = OrderEmailBuilder.Build(TestData.MakeEmailOrder(OrderStatus.Pending, "user-1"));

            Assert.Contains("follow the progress of your order in My Orders", html);
        }

        [Fact]
        public void Cash_On_Delivery_Shows_The_Total_To_Pay_On_Delivery()
        {
            var html = OrderEmailBuilder.Build(TestData.MakeEmailOrder(OrderStatus.Pending, null, paid: false));

            Assert.Contains("Total to pay on delivery", html);
            Assert.Contains("Cash on delivery", html);
        }

        [Fact]
        public void A_Paid_Order_Shows_Total_Paid()
        {
            var html = OrderEmailBuilder.Build(TestData.MakeEmailOrder(OrderStatus.Pending, null, paid: true));

            Assert.Contains("Total paid", html);
            Assert.DoesNotContain("Total to pay on delivery", html);
        }

        [Fact]
        public void The_Discount_Line_Shows_Only_When_There_Is_A_Discount()
        {
            var withDiscount = OrderEmailBuilder.Build(TestData.MakeEmailOrder(OrderStatus.Pending, null, discount: 100));
            var withoutDiscount = OrderEmailBuilder.Build(TestData.MakeEmailOrder(OrderStatus.Pending, null, discount: 0));

            Assert.Contains("Discount", withDiscount);
            Assert.DoesNotContain("Discount", withoutDiscount);
        }

        [Fact]
        public void The_Email_Shows_The_Order_Number_The_Items_And_The_Money()
        {
            var html = OrderEmailBuilder.Build(TestData.MakeEmailOrder(OrderStatus.Pending, null));

            Assert.Contains("Order #77", html);
            Assert.Contains("Gold Chain", html);
            Assert.Contains("1,000 EGP", html);
            Assert.Contains("12 Nile Street", html);
        }

        [Fact]
        public void Names_Are_Made_Safe_So_Nobody_Can_Put_Code_In_The_Email()
        {
            var order = TestData.MakeEmailOrder(OrderStatus.Pending, null);
            order.ReceiverName = "<script>alert(1)</script>";
            order.OrderItems[0].ProductName = "<b>Bad</b> Chain";

            var html = OrderEmailBuilder.Build(order);

            Assert.DoesNotContain("<script>", html);
            Assert.Contains("&lt;script&gt;", html);
            Assert.DoesNotContain("<b>Bad</b>", html);
        }
    }
}