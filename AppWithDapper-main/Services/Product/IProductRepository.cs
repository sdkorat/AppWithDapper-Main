using AppWithDapper.Models;

namespace AppWithDapper.Services.Product
{
    public interface IProductRepository
    {
        Task<List<Products>> GetProductsAsync();
        Task<Products> GetProductByIdAsync(int id);
        Task<int> CreateProductAsync(Products product);
        Task<int> UpdateProductAsync(Products product);
        Task<int> DeleteProductAsync(int id);
        Task<List<ProductReview>> GetAvgCustomerReview();
    }
}
