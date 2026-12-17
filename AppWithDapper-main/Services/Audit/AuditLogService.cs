using AppWithDapper.Models;
using Dapper;
using System.Data;

namespace AppWithDapper.Services.Audit
{
    public class AuditLogService:IAuditLogService
    {
        private readonly IDbConnection _context;

        public AuditLogService(IDbConnection context)
        {
            _context = context;
        }

        public async Task LogAsync(string userId, string action, string tableName, string recordId, string changedData, string ipAddress)
        {
            var auditLog = new AuditLog
            {
                UserId = userId,
                Action = action,
                TableName = tableName,
                RecordId = recordId,
                ChangedData = changedData,
                ActionTime = DateTime.Now,
                IPAddress = ipAddress
            };
            var query = @"INSERT INTO AuditLog (UserId, Action, TableName, RecordId, ChangedData, ActionTime,IPAddress) 
                          VALUES (@UserId, @Action, @TableName, @RecordId, @ChangedData, @ActionTime,@IPAddress)";
            _context.Execute(query, auditLog);
            Console.WriteLine("saved successfully");
        }
    }
}
