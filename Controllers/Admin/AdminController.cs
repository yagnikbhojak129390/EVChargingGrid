using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EVChargingGrid.Controllers.Admin
{
    /// <summary>
    /// Admin area controller for the main admin dashboard.
    /// Uses area-style routing under /admin prefix.
    /// </summary>
    [Authorize(Roles = "Admin")]
    [Route("admin")]
    public class AdminController : Controller
    {
        // GET /admin
        [HttpGet]
        [Route("")]
        public IActionResult Index()
        {
            return View("~/Views/Admin/Index.cshtml");
        }

        // GET /admin/stations
        [HttpGet]
        [Route("stations")]
        public IActionResult Stations()
        {
            return View("~/Views/Admin/Stations.cshtml");
        }

        // GET /admin/slots
        [HttpGet]
        [Route("slots")]
        public IActionResult Slots()
        {
            return View("~/Views/Admin/Slots.cshtml");
        }

        // GET /admin/transformers
        [HttpGet]
        [Route("transformers")]
        public IActionResult Transformers()
        {
            return View("~/Views/Admin/Transformers.cshtml");
        }

        // GET /admin/bookings
        [HttpGet]
        [Route("bookings")]
        public IActionResult Bookings()
        {
            return View("~/Views/Admin/Bookings.cshtml");
        }

        // GET /admin/simulation
        [HttpGet]
        [Route("simulation")]
        public IActionResult Simulation()
        {
            return View("~/Views/Admin/Simulation.cshtml");
        }

        // GET /admin/settings
        [HttpGet]
        [Route("settings")]
        public IActionResult Settings()
        {
            return View("~/Views/Admin/Settings.cshtml");
        }
    }
}
