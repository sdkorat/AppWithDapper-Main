namespace BackendApi.Models
{
    public class CheckoutViewModel
    {
        public List<Products> Cart { get; set; }
        public AddressDetails Address { get; set; }
    }
}
