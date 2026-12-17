namespace AppWithDapper.Models
{
    public class BulkActionRequest
    {
        public string Action { get; set; }
        public List<string> OrderIds { get; set; }
    }
}
