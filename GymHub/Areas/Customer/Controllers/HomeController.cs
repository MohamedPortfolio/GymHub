using CustomerEntity = GymHub.Models.Customer;
using GymHub.ViewModel.Customer;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GymHub.Areas.Customer.Controllers
{
    [Area(CD.CUSTOMER_AREA)]
    public class HomeController : Controller
    {
        private const int DefaultPageSize = 6;

        private readonly IRepository<Gym> _gymRepository;
        private readonly IRepository<Review> _reviewRepository;
        private readonly IRepository<Package> _packageRepository;
        private readonly IRepository<CustomerEntity> _customerRepository;
        private readonly UserManager<ApplicationUser> _userManager;

        public HomeController(
            IRepository<Gym> gymRepository,
            IRepository<Review> reviewRepository,
            IRepository<Package> packageRepository,
            IRepository<CustomerEntity> customerRepository,
            UserManager<ApplicationUser> userManager)
        {
            _gymRepository = gymRepository;
            _reviewRepository = reviewRepository;
            _packageRepository = packageRepository;
            _customerRepository = customerRepository;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index(GymFilterVM filter)
        {
            filter ??= new GymFilterVM();

            // Normalize incoming filter/paging values.
            if (filter.Page < 1) filter.Page = 1;
            var pageSize = DefaultPageSize;
            filter.PageSize = pageSize;
            filter.GymName = string.IsNullOrWhiteSpace(filter.GymName) ? null : filter.GymName.Trim();
            filter.City = string.IsNullOrWhiteSpace(filter.City) ? null : filter.City.Trim();
            if (filter.Governorate.HasValue && !Enum.IsDefined(filter.Governorate.Value)) filter.Governorate = null;
            if (filter.MinRating is < 1 or > 5) filter.MinRating = null;
            if (string.IsNullOrWhiteSpace(filter.Sort)) filter.Sort = "top_rated";

            // Filter dropdowns: governorates come from the enum, areas are grouped per governorate
            // so the area list only shows areas that belong to the selected governorate.
            filter.Governorates = Enum.GetValues<Governorate>()
                .OrderBy(g => PlaceNameHelper.FormatGovernorate(g), StringComparer.OrdinalIgnoreCase)
                .Select(g => new SelectListItem
                {
                    Value = g.ToString(),
                    Text = PlaceNameHelper.FormatGovernorate(g),
                    Selected = filter.Governorate == g
                })
                .ToList();

            var addressEntries = await _gymRepository.Query(isTracked: false)
                .SelectMany(g => g.GymAddresses)
                .Select(a => new { a.Governorate, a.City })
                .Where(a => a.City != null && a.City != "")
                .Distinct()
                .ToListAsync();

            var areasByGovernorate = addressEntries
                .GroupBy(a => a.Governorate.ToString())
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(a => a.City)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(c => PlaceNameHelper.FormatArea(c), StringComparer.OrdinalIgnoreCase)
                        .ToList());

            var allAreas = areasByGovernorate.Values
                .SelectMany(a => a)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(c => PlaceNameHelper.FormatArea(c), StringComparer.OrdinalIgnoreCase)
                .ToList();

            filter.AreasByGovernorate = areasByGovernorate;
            filter.AllAreas = allAreas;
            filter.AreaOptions = filter.Governorate.HasValue
                ? areasByGovernorate.GetValueOrDefault(filter.Governorate.Value.ToString()) ?? new List<string>()
                : allAreas;

            if (filter.City != null)
            {
                filter.City = filter.AreaOptions
                    .FirstOrDefault(a => string.Equals(a, filter.City, StringComparison.OrdinalIgnoreCase));
            }

            // Gyms filtered in SQL by name / governorate / area.
            var gymsQuery = _gymRepository.Query(isTracked: false)
                .Include(g => g.GymAddresses)
                .AsQueryable();

            if (filter.GymName != null)
            {
                var term = filter.GymName;
                gymsQuery = gymsQuery.Where(g =>
                    g.Name.Contains(term) ||
                    (g.Description != null && g.Description.Contains(term)));
            }

            if (filter.Governorate.HasValue)
            {
                var governorate = filter.Governorate.Value;
                var city = filter.City;
                gymsQuery = gymsQuery.Where(g => g.GymAddresses.Any(a =>
                    a.Governorate == governorate && (city == null || a.City == city)));
            }
            else if (filter.City != null)
            {
                var city = filter.City;
                gymsQuery = gymsQuery.Where(g => g.GymAddresses.Any(a => a.City == city));
            }

            var gyms = await gymsQuery
                .OrderBy(g => g.Name)
                .AsNoTracking()
                .ToListAsync();

            // Approved review stats per gym.
            var ratingStats = await _reviewRepository.Query(r => r.Status == true, isTracked: false)
                .GroupBy(r => r.GymId)
                .Select(g => new
                {
                    GymId = g.Key,
                    Average = g.Average(r => (double)r.Stars),
                    Count = g.Count()
                })
                .ToDictionaryAsync(x => x.GymId);

            // Lowest active package price per gym (used for "from" price and price sorting).
            var priceStats = await _packageRepository.Query(p => p.Status, isTracked: false)
                .GroupBy(p => p.Section.GymId)
                .Select(g => new
                {
                    GymId = g.Key,
                    MinPrice = g.Min(p => p.Price)
                })
                .ToDictionaryAsync(x => x.GymId);

            var cards = gyms.Select(g =>
            {
                ratingStats.TryGetValue(g.Id, out var rating);
                priceStats.TryGetValue(g.Id, out var price);

                var primaryAddress = g.GymAddresses.OrderBy(a => a.Id).FirstOrDefault();
                var location = primaryAddress == null
                    ? "Location not specified"
                    : PlaceNameHelper.FormatLocation(primaryAddress.Governorate, primaryAddress.City);

                return new GymCardVM
                {
                    Id = g.Id,
                    Name = g.Name,
                    Description = g.Description,
                    MainImage = g.MainImage,
                    AverageRating = rating != null ? Math.Round(rating.Average, 1) : 0,
                    ReviewsCount = rating?.Count ?? 0,
                    MinPrice = price?.MinPrice,
                    Location = location
                };
            }).ToList();

            if (filter.MinRating.HasValue)
            {
                cards = cards.Where(c => c.AverageRating >= filter.MinRating.Value).ToList();
            }

            cards = filter.Sort switch
            {
                "price_asc" => cards
                    .OrderBy(c => c.MinPrice.HasValue ? 0 : 1)
                    .ThenBy(c => c.MinPrice ?? decimal.MaxValue)
                    .ThenBy(c => c.Name)
                    .ToList(),
                "price_desc" => cards
                    .OrderBy(c => c.MinPrice.HasValue ? 0 : 1)
                    .ThenByDescending(c => c.MinPrice ?? decimal.MinValue)
                    .ThenBy(c => c.Name)
                    .ToList(),
                "name" => cards
                    .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                    .ToList(),
                _ => cards
                    .OrderByDescending(c => c.AverageRating)
                    .ThenByDescending(c => c.ReviewsCount)
                    .ThenBy(c => c.Name)
                    .ToList()
            };

            filter.TotalCount = cards.Count;
            filter.TotalPages = (int)Math.Ceiling(cards.Count / (double)pageSize);
            if (filter.TotalPages > 0 && filter.Page > filter.TotalPages)
                filter.Page = filter.TotalPages;

            filter.Gyms = cards
                .Skip((filter.Page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            // Hero stats are intentionally independent from the active filters.
            filter.TotalGymsCount = await _gymRepository.Query(isTracked: false).CountAsync();
            filter.TotalReviewsCount = ratingStats.Values.Sum(x => x.Count);
            filter.OverallAverageRating = filter.TotalReviewsCount > 0
                ? Math.Round(ratingStats.Values.Sum(x => x.Average * x.Count) / filter.TotalReviewsCount, 1)
                : 0;
            filter.CoveredGovernoratesCount = areasByGovernorate.Count;

            return View(filter);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var gym = await _gymRepository.Query(isTracked: false)
                .Include(g => g.GymAddresses)
                .Include(g => g.GymPhones)
                .Include(g => g.GymSocialMedias)
                .Include(g => g.SubImages)
                .Include(g => g.Reviews).ThenInclude(r => r.Customer)
                .Include(g => g.Products).ThenInclude(p => p.Category)
                .Include(g => g.Products).ThenInclude(p => p.Brand)
                .Include(g => g.Products).ThenInclude(p => p.Sizes)
                .Include(g => g.Products).ThenInclude(p => p.Colors)
                .Include(g => g.Products).ThenInclude(p => p.SubImages)
                .Include(g => g.Sections).ThenInclude(s => s.Packages)
                .Include(g => g.Sections).ThenInclude(s => s.Coaches)
                .AsSplitQuery()
                .AsNoTracking()
                .FirstOrDefaultAsync(g => g.Id == id);

            if (gym == null)
            {
                TempData["Error"] = "Gym not found.";
                return RedirectToAction(nameof(Index));
            }

            var isCustomer = User.Identity?.IsAuthenticated == true && User.IsInRole(CD.CUSTOMER);
            CustomerEntity? currentCustomer = null;
            if (isCustomer)
            {
                var userId = _userManager.GetUserId(User);
                if (!string.IsNullOrEmpty(userId))
                {
                    currentCustomer = await _customerRepository.GetOneAsync(
                        c => c.UserId == userId,
                        isTracked: false);
                }
            }

            var approvedReviews = gym.Reviews
                .Where(r => r.Status == true)
                .OrderByDescending(r => r.CreatedAt)
                .ToList();

            var myReview = currentCustomer != null
                ? gym.Reviews.FirstOrDefault(r => r.CustomerId == currentCustomer.Id)
                : null;

            var vm = new GymDetailsVM
            {
                Id = gym.Id,
                Name = gym.Name,
                Description = gym.Description,
                Email = gym.Email,
                MainImage = gym.MainImage,
                SubImages = gym.SubImages
                    .Select(si => si.SubImage)
                    .Where(si => !string.IsNullOrWhiteSpace(si))
                    .Select(si => si!)
                    .ToList(),
                Addresses = gym.GymAddresses
                    .OrderBy(a => a.Id)
                    .Select(a => new GymAddressVM
                    {
                        Governorate = a.Governorate,
                        City = a.City,
                        Street = a.Street
                    })
                    .ToList(),
                Phones = gym.GymPhones
                    .Select(p => p.Phone)
                    .Where(p => !string.IsNullOrWhiteSpace(p))
                    .Select(p => p!)
                    .ToList(),
                AverageRating = approvedReviews.Count > 0
                    ? Math.Round(approvedReviews.Average(r => r.Stars), 1)
                    : 0,
                ReviewsCount = approvedReviews.Count,
                Reviews = approvedReviews.Select(r => new ReviewVM
                {
                    Id = r.Id,
                    Stars = r.Stars,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt,
                    CustomerName = r.Customer != null
                        ? $"{r.Customer.FName} {r.Customer.LName}".Trim()
                        : "GymHub Member",
                    IsMine = currentCustomer != null && r.CustomerId == currentCustomer.Id
                }).ToList(),
                IsCustomer = isCustomer && currentCustomer != null,
                HasMyReview = myReview != null,
                ReviewForm = new ReviewFormVM
                {
                    GymId = gym.Id,
                    Stars = myReview?.Stars ?? 5,
                    Comment = myReview?.Comment
                }
            };

            BuildSocialLinks(gym.GymSocialMedias, vm.SocialLinks);

            vm.Sections = gym.Sections
                .OrderBy(s => s.Name)
                .Select(s => new SectionDetailsVM
                {
                    Id = s.Id,
                    Name = s.Name,
                    Description = s.Description,
                    MainImage = s.MainImage,
                    Packages = s.Packages
                        .Where(p => p.Status)
                        .OrderBy(p => p.Price)
                        .Select(p => new PackageCardVM
                        {
                            Id = p.Id,
                            Title = p.Title,
                            Price = p.Price,
                            Duration = p.Duration,
                            Invitation = p.Invitation,
                            Freeze = p.Freeze,
                            Massage = p.Massage,
                            Spa = p.Spa,
                            SectionName = s.Name,
                            GymName = gym.Name
                        })
                        .ToList(),
                    Coaches = s.Coaches
                        .Where(c => c.Status)
                        .OrderBy(c => c.FName)
                        .ThenBy(c => c.LName)
                        .Select(c => new CoachCardVM
                        {
                            Id = c.Id,
                            FullName = $"{c.FName} {c.LName}".Trim(),
                            Bio = c.Bio,
                            Price = c.Price,
                            MainImage = c.MainImage,
                            SectionName = s.Name,
                            GymName = gym.Name
                        })
                        .ToList()
                })
                .ToList();

            vm.MinPrice = vm.Sections
                .SelectMany(s => s.Packages)
                .Select(p => (decimal?)p.Price)
                .Min();

            vm.Products = gym.Products
                .Where(p => p.Status)
                .OrderBy(p => p.Name)
                .Select(p => new ProductCardVM
                {
                    Id = p.Id,
                    Name = p.Name,
                    Description = p.Description,
                    Price = p.Price,
                    Stock = p.Stock,
                    MainImage = p.MainImage,
                    CategoryName = p.Category?.Title ?? string.Empty,
                    BrandName = p.Brand?.Name ?? string.Empty,
                    GymName = gym.Name,
                    Sizes = p.Sizes
                        .Where(s => s.Size.HasValue)
                        .OrderBy(s => s.Size)
                        .Select(s => s.Size!.Value.ToString())
                        .Distinct()
                        .ToList(),
                    Colors = p.Colors
                        .Where(c => c.Color.HasValue)
                        .OrderBy(c => c.Color)
                        .Select(c => c.Color!.Value.ToString())
                        .Distinct()
                        .ToList(),
                    SubImages = p.SubImages
                        .Select(si => si.SubImage)
                        .Where(si => !string.IsNullOrWhiteSpace(si))
                        .Select(si => si!)
                        .ToList()
                })
                .ToList();

            return View(vm);
        }

        [HttpGet]
        public IActionResult About()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> Contact()
        {
            var gyms = await _gymRepository.Query(isTracked: false)
                .Include(g => g.GymPhones)
                .OrderBy(g => g.Name)
                .AsNoTracking()
                .ToListAsync();

            var vm = gyms.Select(g => new GymContactVM
            {
                Id = g.Id,
                Name = g.Name,
                Email = g.Email,
                Phones = g.GymPhones
                    .Select(p => p.Phone)
                    .Where(p => !string.IsNullOrWhiteSpace(p))
                    .Select(p => p!)
                    .ToList()
            }).ToList();

            return View(vm);
        }

        private static void BuildSocialLinks(IEnumerable<GymSocialMedia> socials, List<GymSocialLinkVM> links)
        {
            foreach (var social in socials)
            {
                AddSocialLink(links, social.Facebook, "Facebook", "bi-facebook");
                AddSocialLink(links, social.Twitter, "Twitter / X", "bi-twitter-x");
                AddSocialLink(links, social.Instagram, "Instagram", "bi-instagram");
            }
        }

        private static void AddSocialLink(List<GymSocialLinkVM> links, string? url, string label, string icon)
        {
            if (string.IsNullOrWhiteSpace(url))
                return;

            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                return;

            links.Add(new GymSocialLinkVM
            {
                Label = label,
                Url = uri.ToString(),
                Icon = icon
            });
        }
    }
}
