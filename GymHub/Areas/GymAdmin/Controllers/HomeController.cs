namespace GymHub.Areas.GymAdmin.Controllers
{
    [Area(CD.GYM_ADMIN)]
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
