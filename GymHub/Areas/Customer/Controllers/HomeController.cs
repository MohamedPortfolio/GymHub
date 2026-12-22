using GymHub.ViewModel.Customer;

namespace GymHub.Areas.Customer.Controllers
{
    [Area(CD.CUSTOMER_AREA)]
    public class HomeController : Controller
    {
        private readonly IRepository<Gym> _gymRepository;

        public HomeController(IRepository<Gym> gymRepository)
        {
            _gymRepository = gymRepository;
        }

        public async Task<IActionResult> Index(GymCustomerVM gymCustomerVM)
        {
            var gym = new Gym()
            {
                Name = gymCustomerVM.Name,
                Description = gymCustomerVM.Description,
                MainImage = gymCustomerVM.MainImage,

            };
            //gym = await _gymRepository.GetListAsync();
            return View();
        }

        public IActionResult About()
        {
            return View();
        }
    }
}
