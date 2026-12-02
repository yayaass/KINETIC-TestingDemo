namespace AccessoriesStore.Models
{
    public class ProductImage
    {
        public int Id { get; set; }
        public string ImageUrl { get; set; }
        public bool IsMain { get; set; } //marks the photo shown on the product card in Shop All
        public bool IsLifestyle { get; set; } //marks photos of people wearing the product, so the page can show them in their own section.
        public int DisplayOrder { get; set; }

        public int ProductId { get; set; }
        public Product Product { get; set; }
    }
}
