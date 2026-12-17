using System.ComponentModel.DataAnnotations.Schema;

namespace AppWithDapper.Models
{
    public class ProductReview
    {
        public int ReviewId { get; set; }
        public int ProductId { get; set; }
        public int UserId { get; set; }
        public int Rating { get; set; }
        public string Review { get; set; }
        public DateTime CreatedAt { get; set; }= DateTime.Now;

        [NotMapped]
        public int AverageRating { get; set; }= 0;
        [NotMapped]
        public string UserIds { get; set; }
        [NotMapped]
        public string Reviews { get; set; }
    }
}
