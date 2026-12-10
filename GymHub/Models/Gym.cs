using System.ComponentModel.DataAnnotations;
using static System.Collections.Specialized.BitVector32;

namespace GymHub.Models
{
    public class Gym
    {
        [Key]
        public int Id { get; set; }
        //  ده اللي هيعرف النظام إن الـ الجيم ادمن الفلاني هو صاحب الجيم ده وميشوفش غيره
        public string? AdminUserId { get; set; }
        [ForeignKey(nameof(AdminUserId))]
        public ApplicationUser? GymAdmin { get; set; }
        [MaxLength(50)]
        public string Name { get; set; }
        [MaxLength(2000)]
        public string Description { get; set; }
        public string? MainImage { get; set; } = "Default.png";
        [DataType(DataType.EmailAddress)]
        public string Email { get; set; }

        //.Include(...).عشان صفحة تفاصيل الجيم تسحبهم كلهم بـ 
        public ICollection<GymSubImage> SubImages { get; set; } = new List<GymSubImage>();
        public ICollection<GymAddress> GymAddresses { get; set; } = new List<GymAddress>();
        public ICollection<GymPhone> GymPhones { get; set; } = new List<GymPhone>();
        public ICollection<GymSocialMedia> GymSocialMedias { get; set; } = new List<GymSocialMedia>();
        public ICollection<Section> Sections { get; set; } = new List<Section>();
        public ICollection<Product> Products { get; set; } = new List<Product>();
        public ICollection<Review> Reviews { get; set; } = new List<Review>();
        public ICollection<Cart> Carts { get; set; } = new List<Cart>();
        public ICollection<Order> Orders { get; set; } = new List<Order>();
    }
}
