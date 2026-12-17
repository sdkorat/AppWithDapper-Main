using AppWithDapper.Models;
using Dapper;
using Microsoft.Extensions.Caching.Memory;
using System.Data;

namespace AppWithDapper.Services.User
{
    public class UserRepository : IUserRepository
    {
        private readonly IDbConnection _dbConnection;
        private readonly IMemoryCache _cache;
        private readonly string _cacheKey = "UserList";
        public UserRepository(IDbConnection dbConnection,IMemoryCache cache)
        {
            _dbConnection = dbConnection;
            _cache = cache;
        }

        public async Task<List<UserAuth>> GetAlluserAsync()
        {
            if (!_cache.TryGetValue(_cacheKey, out List<UserAuth> user))
            {
                var query = "SELECT * FROM UserCredential";
                user = _dbConnection.Query<UserAuth>(query).ToList();

                var cacheOptions = new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15),
                    SlidingExpiration = TimeSpan.FromMinutes(5)
                };

                _cache.Set(_cacheKey, user, cacheOptions);
            }

            return user;
        }

        public async Task<UserAuth> GetUserByEmailAsync(string email)
        {
            var query = "SELECT * FROM UserCredential WHERE Email = @Email";
            return await _dbConnection.QueryFirstOrDefaultAsync<UserAuth>(query, new { Email = email });
        }

        public async Task<UserAuth> GetUserByUsernameAsync(string username)
        {
            var query = "SELECT * FROM UserCredential WHERE Name = @Name Or Email=@Email";
            return await _dbConnection.QueryFirstOrDefaultAsync<UserAuth>(query, new { Name = username,Email =username });
        }

        public async Task<int> RegisterUserAsync(UserAuth user)
        {
            user.Role = "User";
            var query = @"INSERT INTO UserCredential (Name, Email, PasswordHash,Role,IsDeleted) 
                      VALUES (@Name, @Email, @PasswordHash,@Role,@IsDeleted);
                       SELECT CAST(SCOPE_IDENTITY() AS INT);";
            int createdId = await _dbConnection.ExecuteScalarAsync<int>(query, user);
            return createdId;
        }

        public async Task<int> UpdateUserAsync(UserAuth user)
        {
            user.Role = "User";
            var query = @"UPDATE UserCredential SET PasswordHash=@PasswordHash where Id=@Id";
            return await _dbConnection.ExecuteAsync(query, user);
        }
    }
}
