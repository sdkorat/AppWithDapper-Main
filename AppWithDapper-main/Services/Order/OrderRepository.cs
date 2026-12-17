using AppWithDapper.Models;
using AppWithDapper.Services.Orders;
using AppWithDapper.ViewModel;
using Dapper;
using Microsoft.Extensions.Caching.Memory;
using System.Data;

namespace AppWithDapper.Services.Order
{
    public class OrderRepository : IOrderRepository
    {
        private readonly IDbConnection _context;
        private readonly IMemoryCache _cache;
        private readonly string _cacheKey = "OrderList";

        public OrderRepository(IDbConnection connection, IMemoryCache cache)
        {
            _context = connection;
            _cache = cache;
        }

        public async Task<Guid> CreateOrderAsync(OrderDetail order)
        {
            var orderId = Guid.NewGuid();

            DynamicParameters orderParameters = new();
            orderParameters.Add("@OrderId", orderId, DbType.Guid);
            orderParameters.Add("@FullName", order.FullName, DbType.String);
            orderParameters.Add("@Address", order.Address, DbType.String);
            orderParameters.Add("@Amount", order.Amount, DbType.Decimal);
            orderParameters.Add("@PaymentStatus", order.PaymentStatus.ToString(), DbType.String);
            orderParameters.Add("@CreatedAt", DateTime.Now, DbType.DateTime);
            orderParameters.Add("@IsDeleted", false, DbType.Boolean);

            await _context.ExecuteAsync("InsertOrder", orderParameters, commandType: CommandType.StoredProcedure);

            foreach (var productName in order.ProductNames)
            {
                var productParameters = new DynamicParameters();
                productParameters.Add("@OrderId", orderId, DbType.Guid);
                productParameters.Add("@ProductName", productName, DbType.String);
                productParameters.Add("@isDeleted", false, DbType.Boolean);

                await _context.ExecuteAsync("InsertOrderProduct", productParameters, commandType: CommandType.StoredProcedure);
            }

            _cache.Remove(_cacheKey);

            return orderId; 
        }


        public async Task<int> DeleteOrderAsync(Guid id)
        {
            DynamicParameters parameters = new();
            parameters.Add("@OrderId", id, DbType.Guid);
            int result = _context.Execute("DeleteOrder", parameters, commandType: CommandType.StoredProcedure);
            _cache.Remove(_cacheKey);
            return result;
        }

        public async Task<List<OrderListDetail>> GetOrderAsync()
        {
            if (!_cache.TryGetValue(_cacheKey, out List<OrderListDetail> orders))
            {
                var query = @"
            SELECT 
                o.OrderId, 
                o.FullName, 
                o.Address, 
                o.Amount, 
                o.PaymentStatus, 
                o.CreatedAt, 
                o.IsDeleted, 
                STRING_AGG(oi.ProductName, ', ') AS ProductNames,
                STRING_AGG(oi.Quantity,', ') AS Quantitys
            FROM Orders o
            LEFT JOIN OrderItems oi ON o.OrderId = oi.OrderId
            WHERE o.IsDeleted = 0
            GROUP BY o.OrderId, o.FullName, o.Address, o.Amount, o.PaymentStatus, o.CreatedAt, o.IsDeleted";

                orders = _context.Query<OrderListDetail>(query).ToList();

                var cacheOptions = new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15),
                    SlidingExpiration = TimeSpan.FromMinutes(5)
                };

                _cache.Set(_cacheKey, orders, cacheOptions);
            }

            return orders;
        }

        public async Task<OrderDetail> GetOrderByIdAsync(Guid id)
        {
            DynamicParameters parameters = new();
            parameters.Add("@OrderId", id, DbType.Guid);
            return _context.QueryFirstOrDefault<OrderDetail>("GetOrderById", parameters, commandType: CommandType.StoredProcedure);
        }

        public void RemoveCache(string key)
        {
            if (key == null)
            {
                _cache.Remove("OrderList");
            }
            else
            {
           _cache.Remove(key);
            }
        }

        public async Task<int> UpdateOrderAsync(OrderDetail order)
        {
            DynamicParameters parameters = new();
            parameters.Add("@OrderId", order.OrderId, DbType.Guid);
            parameters.Add("@FullName", order.FullName, DbType.String);
            parameters.Add("@Address", order.Address, DbType.String);
            parameters.Add("@Amount", order.Amount, DbType.Decimal);
            parameters.Add("@PaymentStatus", order.PaymentStatus, DbType.String);
            parameters.Add("@CreatedAt", order.CreatedAt, DbType.DateTime);

            int result = _context.Execute("UpdateOrders", parameters, commandType: CommandType.StoredProcedure);
            _cache.Remove(_cacheKey);
            return result;
        }
    }
}
