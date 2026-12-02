using System.ComponentModel.DataAnnotations;

namespace AccessoriesStore.Models
{
    public class ShippingZone
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Governorate is required")]
        public string Governorate { get; set; }

        [Range(0, 10000, ErrorMessage = "Fee must be 0 or more")]
        public decimal Fee { get; set; }

        [Range(1, 60, ErrorMessage = "Delivery days must be between 1 and 60")]
        public int EstimatedDeliveryDays { get; set; }

        public bool IsActive { get; set; }
    }
}