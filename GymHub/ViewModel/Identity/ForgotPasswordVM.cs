namespace GymHub.ViewModel.Identity
{
    public class ForgotPasswordVM
    {
        [Required]
        public string UserNameOrEmail { get; set; }
    }
}
