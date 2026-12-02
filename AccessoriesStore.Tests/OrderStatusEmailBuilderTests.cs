using AccessoriesStore.Data.Services.Implementations;
using AccessoriesStore.Models;
using Xunit;

namespace AccessoriesStore.Tests
{
    // the status emails: confirmed, shipped, delivered, cancelled
    public class OrderStatusEmailBuilderTests
    {
        [Theory]
        [InlineData(OrderStatus.Confirmed, true)]
        [InlineData(OrderStatus.Shipped, true)]
        [InlineData(OrderStatus.Delivered, true)]
        [InlineData(OrderStatus.Cancelled, true)]
        [InlineData(OrderStatus.Pending, false)]
        public void Only_The_Right_Statuses_Have_An_Email(OrderStatus status, bool expected)
        {
            Assert.Equal(expected, OrderStatusEmailBuilder.HasEmail(status));
        }

        [Theory]
        [InlineData(OrderStatus.Confirmed, "is confirmed")]
        [InlineData(OrderStatus.Shipped, "is on its way")]
        [InlineData(OrderStatus.Delivered, "was delivered")]
        [InlineData(OrderStatus.Cancelled, "was cancelled")]
        public void The_Subject_Matches_The_Status(OrderStatus status, string expectedText)
        {
            var subject = OrderStatusEmailBuilder.GetSubject(TestData.MakeEmailOrder(status, null));

            Assert.Contains("#77", subject);
            Assert.Contains(expectedText, subject);
            Assert.Contains(Brand.Name, subject);
        }

        [Theory]
        [InlineData(OrderStatus.Confirmed, "Good news, Sara.")]
        [InlineData(OrderStatus.Shipped, "Your order is on its way, Sara.")]
        [InlineData(OrderStatus.Delivered, "Your order was delivered.")]
        [InlineData(OrderStatus.Cancelled, "Your order was cancelled.")]
        public void The_Email_Has_The_Right_Title_For_The_Status(OrderStatus status, string expectedTitle)
        {
            var html = OrderStatusEmailBuilder.Build(TestData.MakeEmailOrder(status, null));

            Assert.Contains(expectedTitle, html);
        }

        [Fact]
        public void A_Cancelled_Email_Has_No_Progress_Steps()
        {
            var html = OrderStatusEmailBuilder.Build(TestData.MakeEmailOrder(OrderStatus.Cancelled, null));

            Assert.DoesNotContain("Placed", html);
            Assert.DoesNotContain("Shipped", html);
        }

        [Fact]
        public void The_Other_Emails_Show_The_Four_Progress_Steps()
        {
            var html = OrderStatusEmailBuilder.Build(TestData.MakeEmailOrder(OrderStatus.Confirmed, null));

            Assert.Contains("Placed", html);
            Assert.Contains("Confirmed", html);
            Assert.Contains("Shipped", html);
            Assert.Contains("Delivered", html);
        }

        [Theory]
        [InlineData(OrderStatus.Confirmed)]
        [InlineData(OrderStatus.Shipped)]
        public void A_Guest_Is_Not_Told_To_Use_My_Orders(OrderStatus status)
        {
            var html = OrderStatusEmailBuilder.Build(TestData.MakeEmailOrder(status, null));

            Assert.DoesNotContain("My Orders", html);
        }

        [Theory]
        [InlineData(OrderStatus.Confirmed)]
        [InlineData(OrderStatus.Shipped)]
        public void A_Logged_In_Customer_Is_Told_To_Use_My_Orders(OrderStatus status)
        {
            var html = OrderStatusEmailBuilder.Build(TestData.MakeEmailOrder(status, "user-1"));

            Assert.Contains("My Orders", html);
        }

        [Fact]
        public void The_Delivered_Email_Invites_A_Logged_In_Customer_To_Review()
        {
            var account = OrderStatusEmailBuilder.Build(TestData.MakeEmailOrder(OrderStatus.Delivered, "user-1"));
            var guest = OrderStatusEmailBuilder.Build(TestData.MakeEmailOrder(OrderStatus.Delivered, null));

            Assert.Contains("write a review", account);
            Assert.DoesNotContain("write a review", guest);
        }

        [Fact]
        public void A_Cancelled_Email_Never_Mentions_My_Orders()
        {
            var html = OrderStatusEmailBuilder.Build(TestData.MakeEmailOrder(OrderStatus.Cancelled, "user-1"));

            Assert.DoesNotContain("My Orders", html);
        }

        [Theory]
        [InlineData(OrderStatus.Confirmed, true)]
        [InlineData(OrderStatus.Shipped, true)]
        [InlineData(OrderStatus.Delivered, false)]
        [InlineData(OrderStatus.Cancelled, false)]
        public void The_Delivery_Address_Shows_Only_Before_The_Parcel_Arrives(OrderStatus status, bool shouldShow)
        {
            var html = OrderStatusEmailBuilder.Build(TestData.MakeEmailOrder(status, null));

            Assert.Equal(shouldShow, html.Contains("12 Nile Street"));
        }

        [Fact]
        public void Names_Are_Made_Safe_So_Nobody_Can_Put_Code_In_The_Email()
        {
            var order = TestData.MakeEmailOrder(OrderStatus.Confirmed, null);
            order.ReceiverName = "<script>alert(1)</script>";
            order.AddressLine = "<img src=x onerror=alert(1)>";

            var html = OrderStatusEmailBuilder.Build(order);

            Assert.DoesNotContain("<script>", html);
            Assert.DoesNotContain("<img src=x", html);
        }
    }
}