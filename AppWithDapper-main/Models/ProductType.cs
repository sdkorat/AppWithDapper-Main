using System.ComponentModel.DataAnnotations;

namespace AppWithDapper.Models
{
    public enum ProductType
    {
        Electronics,
        Clothing,
        Grocery,
        Furniture,
        Books
    }
    public enum OrderStatus 
    {
       Pending =0,
       Paid =1
    }
    public enum ProductLable
    {
        [Display(Name = "Ready To Sell")]
        ReadyToSell,
        [Display(Name ="Out Of Stock")]
        OutOfStock,
        [Display(Name = "In Offer Sell")]
        InOfferSell,
    }
}
