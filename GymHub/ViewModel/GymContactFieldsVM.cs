using GymHub.Models;

namespace GymHub.ViewModel
{
    /// <summary>
    /// Reusable fields for a gym's extra contact details: multiple phones, multiple
    /// branches/addresses and gallery images. Shared by the GymAdmin profile and the
    /// SuperAdmin gym create/update forms.
    /// </summary>
    public class GymContactFieldsVM
    {
        public List<string?> AdditionalPhones { get; set; } = new();
        public List<GymAddressInputVM> AdditionalAddresses { get; set; } = new();
        public List<GymSubImageItemVM> SubImages { get; set; } = new();
        public List<int> RemoveSubImageIds { get; set; } = new();
        public List<IFormFile>? SubImageFiles { get; set; }
    }

    public class GymAddressInputVM
    {
        public Governorate Governorate { get; set; } = Governorate.Cairo;
        public string? City { get; set; }
        public string? Street { get; set; }
    }

    public class GymSubImageItemVM
    {
        public int Id { get; set; }
        public string? SubImage { get; set; }
    }
}
