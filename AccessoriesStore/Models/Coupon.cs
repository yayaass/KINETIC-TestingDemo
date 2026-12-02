using System.ComponentModel.DataAnnotations;

namespace AccessoriesStore.Models
{
    public class Coupon
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Coupon code is required")]
        public string Code { get; set; }

        public bool IsPercentage { get; set; }

        [Range(0.01, 100000, ErrorMessage = "Discount must be greater than 0")]
        public decimal DiscountValue { get; set; }

        [Range(0, 1000000, ErrorMessage = "Minimum order must be 0 or more")]
        public decimal MinimumOrderAmount { get; set; }

        public DateTime ExpiryDate { get; set; }

        [Range(1, 1000000, ErrorMessage = "Usage limit must be at least 1")]
        public int UsageLimit { get; set; }

        public int TimesUsed { get; set; }

        public bool IsActive { get; set; }
    }
}