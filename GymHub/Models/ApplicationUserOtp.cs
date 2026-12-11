using Microsoft.AspNetCore.Http.HttpResults;

namespace GymHub.Models
{
    public class ApplicationUserOtp
    {
        [Key]
        public int Id { get; set; }
        public string ApplicationUserId { get; set; }
        [ForeignKey(nameof(ApplicationUserId))]
        ApplicationUser ApplicationUser { get; set; }
        public string OTP { get; set; }
        public bool IsValid { get; set; }
        public DateTime ValidTo { get; set; }
        public DateTime CreatedAt { get; set; }
        public ApplicationUserOtp(string userId, string otp)
        {
            ApplicationUserId = userId;
            OTP = otp;
            CreatedAt = DateTime.UtcNow;
            IsValid = true;
            ValidTo = DateTime.UtcNow.AddMinutes(1);
        }
        public ApplicationUserOtp() { }

    }
    
}
