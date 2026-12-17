using AppWithDapper.Models;
using AppWithDapper.ViewModel;

namespace AppWithDapper.Services.Orders
{
    public interface IOrderRepository
    {
        Task<List<OrderListDetail>> GetOrderAsync();
        Task<OrderDetail> GetOrderByIdAsync(Guid id);
        Task<Guid> CreateOrderAsync(OrderDetail order);
        Task<int> UpdateOrderAsync(OrderDetail order);
        Task<int> DeleteOrderAsync(Guid id);
        void RemoveCache(string key);
    }
}
