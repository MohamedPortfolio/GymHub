namespace GymHub.Areas.SuperAdmin.Controllers
{
    [Area(CD.SUPER_ADMIN)]
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
