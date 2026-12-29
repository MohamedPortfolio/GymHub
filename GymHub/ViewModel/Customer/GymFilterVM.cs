using Microsoft.AspNetCore.Mvc.Rendering;

namespace GymHub.ViewModel.Customer
{
    public class GymFilterVM
    {
        // Filters (input)
        public string? GymName { get; set; }
        public Governorate? Governorate { get; set; }
        public string? City { get; set; }
        public int? MinRating { get; set; }
        public string Sort { get; set; } = "top_rated";

        // Paging
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 9;
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }

        public int FirstItemNumber => TotalCount == 0 ? 0 : ((Page - 1) * PageSize) + 1;
        public int LastItemNumber => Math.Min(Page * PageSize, TotalCount);
        public bool HasPrevious => Page > 1;
        public bool HasNext => Page < TotalPages;

        // Output
        public List<GymCardVM> Gyms { get; set; } = new();
        public List<SelectListItem> Governorates { get; set; } = new();
        public List<string> AreaOptions { get; set; } = new();
        public List<string> AllAreas { get; set; } = new();
        public Dictionary<string, List<string>> AreasByGovernorate { get; set; } = new();

        // Hero stats (unfiltered)
        public int TotalGymsCount { get; set; }
        public int TotalReviewsCount { get; set; }
        public int CoveredGovernoratesCount { get; set; }
        public double OverallAverageRating { get; set; }
    }

    public class GymCardVM
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? MainImage { get; set; }
        public double AverageRating { get; set; }
        public int ReviewsCount { get; set; }
        public decimal? MinPrice { get; set; }
        public string Location { get; set; } = "Location not specified";
    }

    public class GymContactVM
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Email { get; set; }
        public List<string> Phones { get; set; } = new();
    }
}
