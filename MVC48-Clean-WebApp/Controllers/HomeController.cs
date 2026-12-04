using System.Threading.Tasks;
using System.Web.Mvc;
using MVC48.Clean.WebApp.Services;

namespace MVC48.Clean.WebApp.Controllers
{
    public class HomeController : Controller
    {
        private readonly ManagedIdentityGraphService _graphService = new ManagedIdentityGraphService();

        public ActionResult Index()
        {
            return View();
        }

        public async Task<ActionResult> Users()
        {
            var result = await _graphService.GetFirstTwentyUsersAsync();
            return View(result);
        }
    }
}
