namespace GymHub.ViewModel.Customer
{
    public class GymDetailsVM
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Email { get; set; }
        public string? MainImage { get; set; }
        public List<string> SubImages { get; set; } = new();
        public List<GymAddressVM> Addresses { get; set; } = new();
        public List<string> Phones { get; set; } = new();
        public List<GymSocialLinkVM> SocialLinks { get; set; } = new();

        public double AverageRating { get; set; }
        public int ReviewsCount { get; set; }
        public decimal? MinPrice { get; set; }

        public List<SectionDetailsVM> Sections { get; set; } = new();
        public List<ProductCardVM> Products { get; set; } = new();
        public List<ReviewVM> Reviews { get; set; } = new();

        public bool IsCustomer { get; set; }
        public bool HasMyReview { get; set; }
        public ReviewFormVM ReviewForm { get; set; } = new();
    }

    public class GymAddressVM
    {
        public Governorate Governorate { get; set; }
        public string City { get; set; } = string.Empty;
        public string? Street { get; set; }

        public string Display => string.IsNullOrWhiteSpace(Street)
            ? $"{Governorate} - {City}"
            : $"{Governorate} - {City}, {Street}";
    }

    public class GymSocialLinkVM
    {
        public string Label { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string Icon { get; set; } = "bi-link-45deg";
    }

    public class SectionDetailsVM
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? MainImage { get; set; }
        public List<PackageCardVM> Packages { get; set; } = new();
        public List<CoachCardVM> Coaches { get; set; } = new();
    }

    public class PackageCardVM
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int Duration { get; set; }
        public int? Invitation { get; set; }
        public int? Freeze { get; set; }
        public int? Massage { get; set; }
        public int? Spa { get; set; }
        public string SectionName { get; set; } = string.Empty;
        public string GymName { get; set; } = string.Empty;
        public bool IsAvailable { get; set; } = true;
    }

    public class CoachCardVM
    {
        public int Id { get; set; }
        public int CartCoachId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? Bio { get; set; }
        public decimal Price { get; set; }
        public string? MainImage { get; set; }
        public string SectionName { get; set; } = string.Empty;
        public string GymName { get; set; } = string.Empty;
        public bool IsAvailable { get; set; } = true;
    }

    public class ProductCardVM
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public int Stock { get; set; }
        public string? MainImage { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string BrandName { get; set; } = string.Empty;
        public string GymName { get; set; } = string.Empty;
        public List<string> Sizes { get; set; } = new();
        public List<string> Colors { get; set; } = new();
        public List<string> SubImages { get; set; } = new();
    }

    public class ReviewVM
    {
        public int Id { get; set; }
        public int Stars { get; set; }
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; }
        public string CustomerName { get; set; } = "GymHub Member";
        public bool IsMine { get; set; }
    }

    public class ReviewFormVM
    {
        public int GymId { get; set; }

        [Range(1, 5, ErrorMessage = "Please select a rating between 1 and 5 stars.")]
        public int Stars { get; set; } = 5;

        [MaxLength(500, ErrorMessage = "Comment cannot exceed 500 characters.")]
        public string? Comment { get; set; }
    }
}
