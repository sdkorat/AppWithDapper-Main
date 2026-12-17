namespace AppWithDapper.Models
{
    public class AuditLog
    {
        public int Id { get; set; }
        public string UserId { get; set; }
        public string Action { get; set; }
        public string TableName { get; set; }
        public string RecordId { get; set; }
        public string ChangedData { get; set; }
        public DateTime ActionTime { get; set; }
        public string IPAddress { get; set; }
    }
}
