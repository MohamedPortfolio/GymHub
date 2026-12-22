namespace GymHub.ViewModel.Identity
{
    public class VerifyOtpVM
    {
        [Required]
        [StringLength(6, MinimumLength = 6)]
        public string OTP { get; set; } = string.Empty;

        [Required]
        public string UserId { get; set; } = string.Empty;
    }
}
