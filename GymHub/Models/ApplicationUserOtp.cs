using System.Security.Cryptography;
using System.Text;

namespace GymHub.Models
{
    public class ApplicationUserOtp
    {
        public const int LifetimeMinutes = 10;
        public const int MaxAttempts = 5;

        [Key]
        public int Id { get; set; }
        public string ApplicationUserId { get; set; } = string.Empty;
        [ForeignKey(nameof(ApplicationUserId))]
        public ApplicationUser? ApplicationUser { get; set; }
        [MaxLength(64)]
        public string OTP { get; set; } = string.Empty;
        public bool IsValid { get; set; }
        public int Attempts { get; set; }
        public DateTime ValidTo { get; set; }
        public DateTime CreatedAt { get; set; }

        public ApplicationUserOtp(string userId, string otp)
        {
            ApplicationUserId = userId;
            OTP = HashOtp(otp);
            CreatedAt = DateTime.UtcNow;
            IsValid = true;
            ValidTo = DateTime.UtcNow.AddMinutes(LifetimeMinutes);
        }

        public ApplicationUserOtp() { }

        public static string HashOtp(string otp) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(otp)));
    }
}
