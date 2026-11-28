using Microsoft.AspNetCore.Mvc;

namespace EVChargingGrid.Controllers
{
    /// <summary>
    /// Serves booking and my-bookings pages.
    /// </summary>
    public class BookingController : Controller
    {
        // GET /booking
        [HttpGet]
        [Route("booking")]
        public IActionResult Index()
        {
            return View();
        }

        // GET /my-bookings
        [HttpGet]
        [Route("my-bookings")]
        public IActionResult MyBookings()
        {
            return View();
        }
    }
}
