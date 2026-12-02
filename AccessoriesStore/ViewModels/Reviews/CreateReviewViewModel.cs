using System.ComponentModel.DataAnnotations;

namespace AccessoriesStore.ViewModels.Reviews
{
    public class CreateReviewViewModel
    {
        public int ProductId { get; set; }

        [Range(1, 5, ErrorMessage = "Please choose a rating from 1 to 5")]
        public int Rating { get; set; }

        [Required(ErrorMessage = "Please write a comment")]
        [StringLength(1000, MinimumLength = 3, ErrorMessage = "The comment must be between 3 and 1000 characters")]
        public string Comment { get; set; }
    }
}