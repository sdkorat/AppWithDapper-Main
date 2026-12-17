namespace AppWithDapper.ViewModel
{
    public class OrderListDetail
    {
        public Guid OrderId { get; set; }
        public string FullName { get; set; }
        public string Address { get; set; }
        public decimal Amount { get; set; }
        public string PaymentStatus { get; set; }
        public DateTime CreatedAt { get; set; }
        public string ProductNames { get; set; }
        public string Quantitys { get; set; }
        public bool IsDeleted { get; set; }
    }
}
