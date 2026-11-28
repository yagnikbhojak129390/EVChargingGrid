using Microsoft.AspNetCore.Mvc;

namespace EVChargingGrid.Controllers
{
    /// <summary>
    /// Handles user authentication: login and registration.
    /// Auth state is managed via localStorage on the client side.
    /// The server renders the forms; actual credential validation runs in JavaScript.
    /// </summary>
    public class AuthController : Controller
    {
        // GET /login
        [HttpGet]
        [Route("login")]
        public IActionResult Login()
        {
            return View();
        }

        // GET /register
        [HttpGet]
        [Route("register")]
        public IActionResult Register()
        {
            return View();
        }
    }
}
