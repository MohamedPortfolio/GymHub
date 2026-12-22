namespace GymHub.ViewModel.Customer
{
    public class GymCustomerVM
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string? MainImage { get; set; } = "Default.png";
        public IFormFile formFile { get; set; }
    }
}
