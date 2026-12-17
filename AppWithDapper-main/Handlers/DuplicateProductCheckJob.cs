using AppWithDapper.Models;
using Dapper;
using System.Data;

namespace AppWithDapper.Handlers
{
    public class DuplicateProductCheckJob
    {
            private readonly IDbConnection _dbConnection;

            public DuplicateProductCheckJob(IDbConnection dbConnection)
            {
                _dbConnection = dbConnection;
            }

            public async Task ExecuteAsync()
            {
                try
                {
                    string query = @"
                    WITH DuplicateProducts AS (
                    SELECT ProductId, ProductName, ROW_NUMBER() OVER (PARTITION BY ProductName ORDER BY ProductId) AS RowNum
                    FROM Products
                                    )
                    DELETE FROM Products
                    WHERE ProductId IN (
                        SELECT ProductId
                        FROM DuplicateProducts
                        WHERE RowNum > 1
                    )
                ";

                var result =  _dbConnection.Query<DuplicateProductCheckJob>(query);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error occurred while checking for duplicates: {ex.Message}");
                }
            }
        
    }
    
}
