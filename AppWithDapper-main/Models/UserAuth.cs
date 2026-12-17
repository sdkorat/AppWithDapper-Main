using System.ComponentModel.DataAnnotations;

namespace AppWithDapper.Models
{
    public class UserAuth
    {
        [Key]
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Email { get; set; } = "";
        public string PasswordHash { get; set; } = "";

        public string Role { get; set; }
        public bool IsDeleted { get; set; } = false;
    }
}
