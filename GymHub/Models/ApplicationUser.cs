
using Microsoft.AspNetCore.Identity;

namespace GymHub.Models
{
    public class ApplicationUser : IdentityUser
    {
        // الاسم الكامل: مفيد عشان نعرض "أهلاً يا فلان" في الـ ناف بار لأي دور
        [MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        // تاريخ إنشاء الحساب
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        //  اختياري لربط الحسابات مع الجيم أو العملاء
        public Customer? Customer { get; set; }
        public Gym? Gym { get; set; }
    }
}
