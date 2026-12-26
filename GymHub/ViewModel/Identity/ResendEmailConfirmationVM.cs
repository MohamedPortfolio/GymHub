namespace GymHub.ViewModel.Identity
{
    public class ResendEmailConfirmationVM
    {
        [Required]
        public string UserNameOrEmail { get; set; }
    }
}
