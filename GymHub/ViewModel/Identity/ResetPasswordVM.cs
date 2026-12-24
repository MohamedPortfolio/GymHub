namespace GymHub.ViewModel.Identity
{
    public class ResetPasswordVM
    {
        [Required]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password), Compare(nameof(NewPassword))]
        public string ConfirmPassword { get; set; } = string.Empty;

        // Opaque one-time ticket referencing the reset token stored server-side.
        [Required]
        public string Ticket { get; set; } = string.Empty;
    }
}
