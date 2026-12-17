namespace AppWithDapper.Models
{
    public class Products
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = "";
        public string Brand { get; set; } = "";
        public string Category { get; set; } = "";
        public decimal Price { get; set; }
        public string Description { get; set; } = "";

        public DateTime CreatedAt { get; set; }
        public string FilePath { get; set; } = "";
        public int Quantity { get; set; }
        public bool IsDeleted { get; set; } = false;

        public string ProductLable { get; set; } = "";
    }
}
