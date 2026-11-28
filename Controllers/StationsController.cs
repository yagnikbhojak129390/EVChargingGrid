using Microsoft.AspNetCore.Mvc;

namespace EVChargingGrid.Controllers
{
    /// <summary>
    /// Serves station listing and station detail pages.
    /// Data is fetched from localStorage on the client side.
    /// </summary>
    public class StationsController : Controller
    {
        // GET /stations
        [HttpGet]
        [Route("stations")]
        public IActionResult Index()
        {
            return View();
        }

        // GET /stations/details/{id?} or /stations/details?id=...
        [HttpGet]
        [Route("stations/details/{id?}")]
        [Route("stations/details")]
        public IActionResult Details(string? id, [FromQuery] string? idQuery)
        {
            ViewBag.StationId = id ?? idQuery ?? HttpContext.Request.Query["id"].ToString();
            return View();
        }
    }
}
