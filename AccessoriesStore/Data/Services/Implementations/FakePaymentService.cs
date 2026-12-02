using AccessoriesStore.Data.Services.Interfaces;

namespace AccessoriesStore.Data.Services.Implementations
{
    // TEST MODE ONLY: nothing here talks to a bank.
    // The card number and CVV are checked and then thrown away, they are never stored or logged.
    public class FakePaymentService : IPaymentService
    {
        public Dictionary<string, string> ValidateCard(CardPayment card)
        {
            var errors = new Dictionary<string, string>();

            string digits = OnlyDigits(card.CardNumber);

            if (digits.Length < 13 || digits.Length > 19 || !PassesLuhn(digits))
            {
                errors["CardNumber"] = "Enter a valid card number.";
            }

            if (string.IsNullOrWhiteSpace(card.CardName) || card.CardName.Trim().Length < 2)
            {
                errors["CardName"] = "Enter the name on the card.";
            }

            if (!IsExpiryValid(card.CardExpiry))
            {
                errors["CardExpiry"] = "Enter a valid expiry date (MM/YY) that is not in the past.";
            }

            if (OnlyDigits(card.CardCvv).Length != 3)
            {
                errors["CardCvv"] = "Enter the 3-digit security code.";
            }

            return errors;
        }

        public async Task<PaymentResult> ChargeAsync(CardPayment card)
        {
            // pretend we are talking to a bank
            await Task.Delay(1200);

            string digits = OnlyDigits(card.CardNumber);

            var result = new PaymentResult();
            result.Brand = GetBrand(digits);
            result.Last4 = digits.Substring(digits.Length - 4);

            // test cards that are always declined
            if (digits == "4000000000000002")
            {
                result.Success = false;
                result.Message = "Your card was declined (test card). Please try another card.";
                return result;
            }

            if (digits == "4000000000009995")
            {
                result.Success = false;
                result.Message = "Insufficient funds (test card). Please try another card.";
                return result;
            }

            result.Success = true;
            result.Reference = "TEST-" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
            return result;
        }

        private string OnlyDigits(string? text)
        {
            return new string((text ?? "").Where(c => c >= '0' && c <= '9').ToArray());
        }

        // the standard check every real card number passes
        private bool PassesLuhn(string digits)
        {
            int sum = 0;
            bool doubleIt = false;

            for (int i = digits.Length - 1; i >= 0; i--)
            {
                int digit = digits[i] - '0';

                if (doubleIt)
                {
                    digit = digit * 2;

                    if (digit > 9)
                    {
                        digit = digit - 9;
                    }
                }

                sum = sum + digit;
                doubleIt = !doubleIt;
            }

            return sum % 10 == 0;
        }

        private bool IsExpiryValid(string? expiry)
        {
            if (string.IsNullOrWhiteSpace(expiry))
            {
                return false;
            }

            string[] parts = expiry.Trim().Split('/');

            if (parts.Length != 2)
            {
                return false;
            }

            if (!int.TryParse(parts[0], out int month) || !int.TryParse(parts[1], out int year))
            {
                return false;
            }

            if (month < 1 || month > 12)
            {
                return false;
            }

            if (year < 100)
            {
                year = year + 2000;
            }

            if (year < 2000 || year > 2100)
            {
                return false;
            }

            // a card works until the last day of its expiry month
            DateTime lastDay = new DateTime(year, month, 1).AddMonths(1).AddDays(-1);
            return lastDay.Date >= DateTime.Now.Date;
        }

        private string GetBrand(string digits)
        {
            if (digits.StartsWith("4"))
            {
                return "Visa";
            }

            if (digits.Length >= 2)
            {
                int firstTwo = int.Parse(digits.Substring(0, 2));

                if (firstTwo >= 51 && firstTwo <= 55)
                {
                    return "Mastercard";
                }
            }

            if (digits.Length >= 4)
            {
                int firstFour = int.Parse(digits.Substring(0, 4));

                if (firstFour >= 2221 && firstFour <= 2720)
                {
                    return "Mastercard";
                }
            }

            return "Card";
        }
    }
}