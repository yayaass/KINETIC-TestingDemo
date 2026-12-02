using System.ComponentModel.DataAnnotations;
using AccessoriesStore.Models;

namespace AccessoriesStore.ViewModels.Checkout
{
    public class CheckoutViewModel
    {
        // ---------- the form ----------
        [Required(ErrorMessage = "Full name is required")]
        [StringLength(100, ErrorMessage = "The name can't be longer than 100 characters")]
        [Display(Name = "Full name")]
        public string ReceiverName { get; set; }

        [Required(ErrorMessage = "Phone is required")]
        [RegularExpression(@"^01[0125][0-9]{8}$", ErrorMessage = "Enter a valid Egyptian mobile number (e.g. 01012345678)")]
        public string Phone { get; set; }

        [EmailAddress(ErrorMessage = "Enter a valid email")]
        [StringLength(150, ErrorMessage = "The email can't be longer than 150 characters")]
        public string? Email { get; set; }

        [Required(ErrorMessage = "Please choose a governorate")]
        [StringLength(50, ErrorMessage = "Please choose a governorate from the list")]
        public string Governorate { get; set; }

        [Required(ErrorMessage = "City is required")]
        [StringLength(100, ErrorMessage = "The city can't be longer than 100 characters")]
        public string City { get; set; }

        [Required(ErrorMessage = "Address is required")]
        [StringLength(300, ErrorMessage = "The address can't be longer than 300 characters")]
        [Display(Name = "Address")]
        public string AddressLine { get; set; }

        [StringLength(500, ErrorMessage = "The notes can't be longer than 500 characters")]
        public string? Notes { get; set; }

        [StringLength(50, ErrorMessage = "The coupon code is too long")]
        [Display(Name = "Coupon code")]
        public string? CouponCode { get; set; }

        // ---------- payment ----------
        public PaymentMethod PaymentMethod { get; set; }

        // card fields: only used when the customer picks the card tab (test mode, never stored)
        [StringLength(25, ErrorMessage = "The card number is too long")]
        [Display(Name = "Card number")]
        public string? CardNumber { get; set; }

        [StringLength(100, ErrorMessage = "The name on the card is too long")]
        [Display(Name = "Name on card")]
        public string? CardName { get; set; }

        [StringLength(7, ErrorMessage = "The expiry is too long")]
        [Display(Name = "Expiry")]
        public string? CardExpiry { get; set; }

        [StringLength(4, ErrorMessage = "The security code is too long")]
        [Display(Name = "Security code")]
        public string? CardCvv { get; set; }

        // ---------- for display only ----------
        public List<CartItem>? Items { get; set; }
        public List<ShippingZone>? ShippingZones { get; set; }
        public decimal Subtotal { get; set; }
    }
}