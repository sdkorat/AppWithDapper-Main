namespace AppWithDapper.Services.Audit
{
    public interface IAuditLogService
    {
        Task LogAsync(string userId, string action, string tableName, string recordId, string changedData, string ipAddress);

    }
}
