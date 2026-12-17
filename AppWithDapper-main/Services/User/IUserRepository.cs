using AppWithDapper.Models;

namespace AppWithDapper.Services.User
{
    public interface IUserRepository
    {
        Task<UserAuth> GetUserByUsernameAsync(string username);
        Task<UserAuth> GetUserByEmailAsync(string Email);

        Task<int> RegisterUserAsync(UserAuth user);
        Task<int> UpdateUserAsync(UserAuth user);

        Task<List<UserAuth>> GetAlluserAsync();

    }
}
