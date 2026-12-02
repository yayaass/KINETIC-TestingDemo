using System.ComponentModel.DataAnnotations;

namespace AccessoriesStore.Models
{
    public class Category
    {
        public int Id { get; set; }
        [Required(ErrorMessage = "Category name is required")]
        public string Name { get; set; }

        [Required(ErrorMessage = "Description is required")]
        public string Description { get; set; }

        [Required(ErrorMessage = "Image name is required")]
        public string ImageUrl { get; set; }

        public List<Product> Products { get; set; }

    }
}
