using System.ComponentModel.DataAnnotations;

namespace AppWithDapper.Models
{
    public class CustomerSupport
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string Name { get; set; } = "";
        [Required]
        public string Email { get; set; } = "";
        [Required]
        public string Phone { get; set; } = "";
        
        [Required]
        public string Subject { get; set; } = "";
        public string Message { get; set; } = "";
        public bool IsSolved { get; set; } = false;

        public DateTime CreatedAt { get; set; }= DateTime.Now;
    }
}
