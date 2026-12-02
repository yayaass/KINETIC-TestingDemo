using System.ComponentModel.DataAnnotations;
using AccessoriesStore.ViewModels.Account;
using AccessoriesStore.ViewModels.Checkout;
using AccessoriesStore.ViewModels.Reviews;
using Xunit;

namespace AccessoriesStore.Tests
{
    // checks the rules written on the forms (the same rules the website runs on every post)
    public class ViewModelValidationTests
    {
        private static List<string> ProblemsOf(object model)
        {
            var results = new List<ValidationResult>();
            Validator.TryValidateObject(model, new ValidationContext(model), results, true);

            return results.SelectMany(r => r.MemberNames).ToList();
        }

        private static CheckoutViewModel GoodCheckout()
        {
            var model = new CheckoutViewModel();
            model.ReceiverName = "Sara Ahmed";
            model.Phone = "01012345678";
            model.Email = "sara@test.com";
            model.Governorate = "Cairo";
            model.City = "Nasr City";
            model.AddressLine = "12 Nile Street";

            return model;
        }

        // ===================== checkout =====================

        [Fact]
        public void A_Good_Checkout_Form_Passes()
        {
            Assert.Empty(ProblemsOf(GoodCheckout()));
        }

        [Fact]
        public void An_Empty_Checkout_Form_Reports_Every_Required_Field()
        {
            var problems = ProblemsOf(new CheckoutViewModel());

            Assert.Contains("ReceiverName", problems);
            Assert.Contains("Phone", problems);
            Assert.Contains("Governorate", problems);
            Assert.Contains("City", problems);
            Assert.Contains("AddressLine", problems);
        }

        [Theory]
        [InlineData("01012345678", true)]
        [InlineData("01112345678", true)]
        [InlineData("01212345678", true)]
        [InlineData("01512345678", true)]
        [InlineData("01312345678", false)]
        [InlineData("0101234567", false)]
        [InlineData("010123456789", false)]
        [InlineData("abc", false)]
        public void The_Egyptian_Phone_Number_Rule_Works(string phone, bool shouldPass)
        {
            var model = GoodCheckout();
            model.Phone = phone;

            Assert.Equal(shouldPass, !ProblemsOf(model).Contains("Phone"));
        }

        [Fact]
        public void The_Email_Is_Optional_But_Must_Be_Valid_When_Given()
        {
            var noEmail = GoodCheckout();
            noEmail.Email = null;

            var badEmail = GoodCheckout();
            badEmail.Email = "not-an-email";

            Assert.Empty(ProblemsOf(noEmail));
            Assert.Contains("Email", ProblemsOf(badEmail));
        }

        [Theory]
        [InlineData("Notes", 500, true)]
        [InlineData("Notes", 501, false)]
        [InlineData("AddressLine", 300, true)]
        [InlineData("AddressLine", 301, false)]
        [InlineData("ReceiverName", 100, true)]
        [InlineData("ReceiverName", 101, false)]
        [InlineData("City", 100, true)]
        [InlineData("City", 101, false)]
        [InlineData("CouponCode", 50, true)]
        [InlineData("CouponCode", 51, false)]
        public void Checkout_Texts_Have_A_Maximum_Length(string field, int length, bool shouldPass)
        {
            var model = GoodCheckout();
            string text = new string('a', length);

            if (field == "Notes") { model.Notes = text; }
            if (field == "AddressLine") { model.AddressLine = text; }
            if (field == "ReceiverName") { model.ReceiverName = text; }
            if (field == "City") { model.City = text; }
            if (field == "CouponCode") { model.CouponCode = text; }

            Assert.Equal(shouldPass, !ProblemsOf(model).Contains(field));
        }

        // ===================== reviews =====================

        private static CreateReviewViewModel GoodReview()
        {
            var model = new CreateReviewViewModel();
            model.ProductId = 1;
            model.Rating = 5;
            model.Comment = "Great quality, I love it.";

            return model;
        }

        [Fact]
        public void A_Good_Review_Passes()
        {
            Assert.Empty(ProblemsOf(GoodReview()));
        }

        [Theory]
        [InlineData(0, false)]
        [InlineData(1, true)]
        [InlineData(5, true)]
        [InlineData(6, false)]
        [InlineData(-3, false)]
        public void The_Rating_Must_Be_From_1_To_5(int rating, bool shouldPass)
        {
            var model = GoodReview();
            model.Rating = rating;

            Assert.Equal(shouldPass, !ProblemsOf(model).Contains("Rating"));
        }

        [Theory]
        [InlineData("", false)]
        [InlineData("   ", false)]
        [InlineData("ab", false)]
        [InlineData("abc", true)]
        public void The_Comment_Cannot_Be_Empty_Or_Too_Short(string comment, bool shouldPass)
        {
            var model = GoodReview();
            model.Comment = comment;

            Assert.Equal(shouldPass, !ProblemsOf(model).Contains("Comment"));
        }

        [Fact]
        public void The_Comment_Cannot_Be_Longer_Than_1000_Characters()
        {
            var ok = GoodReview();
            ok.Comment = new string('a', 1000);

            var tooLong = GoodReview();
            tooLong.Comment = new string('a', 1001);

            Assert.Empty(ProblemsOf(ok));
            Assert.Contains("Comment", ProblemsOf(tooLong));
        }

        // ===================== register and login =====================

        private static RegisterViewModel GoodRegister()
        {
            var model = new RegisterViewModel();
            model.FullName = "Sara Ahmed";
            model.Email = "sara@test.com";
            model.Password = "Good@1234";
            model.ConfirmPassword = "Good@1234";

            return model;
        }

        [Fact]
        public void A_Good_Register_Form_Passes()
        {
            Assert.Empty(ProblemsOf(GoodRegister()));
        }

        [Fact]
        public void A_Short_Password_Is_Refused_On_The_Form()
        {
            var model = GoodRegister();
            model.Password = "abc12";
            model.ConfirmPassword = "abc12";

            Assert.Contains("Password", ProblemsOf(model));
        }

        [Fact]
        public void Passwords_That_Do_Not_Match_Are_Refused()
        {
            var model = GoodRegister();
            model.ConfirmPassword = "Different@1234";

            Assert.Contains("ConfirmPassword", ProblemsOf(model));
        }

        [Fact]
        public void A_Very_Long_Password_Or_Name_Is_Refused()
        {
            var longPassword = GoodRegister();
            longPassword.Password = new string('a', 101) + "1";
            longPassword.ConfirmPassword = longPassword.Password;

            var longName = GoodRegister();
            longName.FullName = new string('a', 101);

            Assert.Contains("Password", ProblemsOf(longPassword));
            Assert.Contains("FullName", ProblemsOf(longName));
        }

        [Fact]
        public void The_Login_Form_Needs_An_Email_And_A_Password_Of_A_Sane_Size()
        {
            var good = new LoginViewModel();
            good.Email = "sara@test.com";
            good.Password = "Good@1234";

            var empty = new LoginViewModel();

            var hugePassword = new LoginViewModel();
            hugePassword.Email = "sara@test.com";
            hugePassword.Password = new string('a', 101);

            Assert.Empty(ProblemsOf(good));
            Assert.Contains("Email", ProblemsOf(empty));
            Assert.Contains("Password", ProblemsOf(empty));
            Assert.Contains("Password", ProblemsOf(hugePassword));
        }
    }
}