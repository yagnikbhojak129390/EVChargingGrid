using Microsoft.AspNetCore.Mvc;

namespace EVChargingGrid.Controllers
{
    /// <summary>
    /// Serves the user profile page.
    /// </summary>
    public class ProfileController : Controller
    {
        // GET /profile
        [HttpGet]
        [Route("profile")]
        public IActionResult Index()
        {
            return View();
        }
    }
}
