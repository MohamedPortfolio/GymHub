using System.ComponentModel.DataAnnotations;

namespace GymHub.ViewModel
{
    public class LoginVM
    {
        [Required(ErrorMessage = "Please enter your username or email")]
        public string UserNameOrEmail { get; set; }

        [Required(ErrorMessage = "Please enter your password")]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        public bool RememberMe { get; set; }
    }
}