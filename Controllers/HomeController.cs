using EVChargingGrid.Models.ViewModels;
using EVChargingGrid.Services;
using Microsoft.AspNetCore.Mvc;

namespace EVChargingGrid.Controllers
{
    /// <summary>
    /// Serves the public-facing landing page and About section.
    /// </summary>
    public class HomeController : Controller
    {
        private readonly ISeedDataService _seedData;

        public HomeController(ISeedDataService seedData)
        {
            _seedData = seedData;
        }

        // GET /
        public IActionResult Index()
        {
            var model = new HomeViewModel
            {
                TotalStations = _seedData.GetDefaultStations().Count(),
                TotalSlots = _seedData.GetDefaultSlots().Count()
            };
            return View(model);
        }

        // GET /Home/Error
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View();
        }
    }
}
