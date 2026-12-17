namespace BackendApi.Models
{
    public class Orders
    {
        public Guid OrderId { get; set; } = Guid.NewGuid();
        public string FullName { get; set; }
        public string Address { get; set; }
        public decimal Amount { get; set; }
        public string PaymentStatus { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string ProductName { get; set; } = "";
    }
}
