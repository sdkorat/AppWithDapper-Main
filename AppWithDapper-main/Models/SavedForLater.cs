namespace AppWithDapper.Models
{
    public class SavedForLater
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int ProductId { get; set; }
        public DateTime SavedAt { get; set; }
    }
}
