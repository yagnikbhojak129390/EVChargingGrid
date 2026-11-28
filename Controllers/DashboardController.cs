using Microsoft.AspNetCore.Mvc;

namespace EVChargingGrid.Controllers
{
    /// <summary>
    /// Serves the user dashboard page.
    /// </summary>
    public class DashboardController : Controller
    {
        // GET /dashboard
        [HttpGet]
        [Route("dashboard")]
        public IActionResult Index()
        {
            return View();
        }
    }
}
