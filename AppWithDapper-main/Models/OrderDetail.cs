namespace AppWithDapper.Models
{
    public class OrderDetail
    {
        public Guid OrderId { get; set; } = Guid.NewGuid();
        public string FullName { get; set; }
        public string Address { get; set; }
        public decimal Amount { get; set; }
        public string PaymentStatus { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string ProductName { get; set; } = "";
        public int Quantity { get; set; }
        public bool IsDeleted { get; set; } = false;
        public List<string> ProductNames { get; set; }
    }
}
