using System.ComponentModel.DataAnnotations;

namespace AppWithDapper.ViewModel
{
    public class ForgotPasswordViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; }
    }
}
