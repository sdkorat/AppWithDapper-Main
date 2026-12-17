using AppWithDapper.Models;
using Dapper;
using Microsoft.Extensions.Caching.Memory;
using OfficeOpenXml;
using System.Data;

namespace AppWithDapper.Services.Product
{
    public class ProductRepository : IProductRepository
    {
        private readonly IDbConnection _context;
        private readonly IMemoryCache _cache;
        private readonly string _cacheKey = "ProductsList";

        public ProductRepository(IDbConnection context, IMemoryCache cache)
        {
            _context = context;
            _cache = cache;
        }

        public async Task<List<Products>> GetProductsAsync()
        {
            if (!_cache.TryGetValue(_cacheKey, out List<Products> products))
            {
                var query = "SELECT * FROM Products Where IsDeleted = 0";
                products = _context.Query<Products>(query).ToList();

                var cacheOptions = new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15),
                    SlidingExpiration = TimeSpan.FromMinutes(5)
                };

                _cache.Set(_cacheKey, products, cacheOptions);
            }

            return products;
        }

        public async Task<Products> GetProductByIdAsync(int id)
        {
            DynamicParameters parameters = new();
            parameters.Add("@ProductId", id, DbType.Int32);
            return _context.QueryFirstOrDefault<Products>("GetProductById", parameters, commandType: CommandType.StoredProcedure);
        }

        public async Task<int> CreateProductAsync(Products product)
        {
            DynamicParameters parameters = new();
            parameters.Add("@ProductName", product.ProductName, DbType.String);
            parameters.Add("@Brand", product.Brand, DbType.String);
            parameters.Add("@Category", product.Category, DbType.String);
            parameters.Add("@Price", product.Price, DbType.Decimal);
            parameters.Add("@Description", product.Description, DbType.String);
            parameters.Add("@CreatedAt", DateTime.Now, DbType.DateTime);
            parameters.Add("@FilePath", product.FilePath, DbType.String);
            parameters.Add("@Quantity", 100, DbType.Int64);
            parameters.Add("@ProductLable", product.ProductLable, DbType.String);

            int result = _context.Execute("InsertProduct", parameters, commandType: CommandType.StoredProcedure);
            _cache.Remove(_cacheKey);
            return result;
        }

        public async Task<int> UpdateProductAsync(Products product)
        {
            DynamicParameters parameters = new();
            parameters.Add("@ProductId", product.ProductId, DbType.Int32);
            parameters.Add("@ProductName", product.ProductName, DbType.String);
            parameters.Add("@Brand", product.Brand, DbType.String);
            parameters.Add("@Category", product.Category, DbType.String);
            parameters.Add("@Price", product.Price, DbType.Decimal);
            parameters.Add("@Description", product.Description, DbType.String);
            parameters.Add("@CreatedAt", DateTime.Now, DbType.DateTime);
            parameters.Add("@FilePath", product.FilePath, DbType.String);
            parameters.Add("@ProductLable", product.ProductLable, DbType.String);

            int result = _context.Execute("UpdateProduct", parameters, commandType: CommandType.StoredProcedure);
            _cache.Remove(_cacheKey);
            return result;
        }

        public async Task<int> DeleteProductAsync(int id)
        {
            DynamicParameters parameters = new();
            parameters.Add("@ProductId", id, DbType.Int32);
            int result = _context.Execute("DeleteProduct", parameters, commandType: CommandType.StoredProcedure);
            _cache.Remove(_cacheKey);
            return result;
        }

        public async Task<List<ProductReview>> GetAvgCustomerReview()
        {
            var query = @"SELECT ProductId, AVG(Rating) AS AverageRating,STRING_AGG(UserId, ', ') AS UserIds,STRING_AGG(Review,',') As Reviews
                          FROM 
                          ProductReview GROUP BY ProductId";
            var avgRating = _context.Query<ProductReview>(query).ToList();
            return avgRating;
        }
    }
}
