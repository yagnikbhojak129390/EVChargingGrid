using System.Security.Claims;
using EVChargingGrid.Data;
using EVChargingGrid.Models;
using EVChargingGrid.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EVChargingGrid.Controllers.Api
{
    [ApiController]
    [Route("api")]
    public class GridApiController : ControllerBase
    {
        private readonly IStationRepository _stationRepo;
        private readonly ISlotRepository _slotRepo;
        private readonly ITransformerRepository _transformerRepo;
        private readonly IBookingRepository _bookingRepo;
        private readonly IUserRepository _userRepo;
        private readonly ISystemSettingsRepository _settingsRepo;
        private readonly IAllocationService _allocationService;
        private readonly IConfiguration _configuration;

        public GridApiController(
            IStationRepository stationRepo,
            ISlotRepository slotRepo,
            ITransformerRepository transformerRepo,
            IBookingRepository bookingRepo,
            IUserRepository userRepo,
            ISystemSettingsRepository settingsRepo,
            IAllocationService allocationService,
            IConfiguration configuration)
        {
            _stationRepo = stationRepo;
            _slotRepo = slotRepo;
            _transformerRepo = transformerRepo;
            _bookingRepo = bookingRepo;
            _userRepo = userRepo;
            _settingsRepo = settingsRepo;
            _allocationService = allocationService;
            _configuration = configuration;
        }

        // ── Bootstrap (Single-Request Sync) ──────────────────────────────────────

        [HttpGet("bootstrap")]
        public IActionResult GetBootstrap()
        {
            var bookings = User.Identity?.IsAuthenticated == true
                ? (User.IsInRole("Admin")
                    ? _bookingRepo.GetAll()
                    : _bookingRepo.GetByUserId(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty))
                : new List<Booking>();

            return Ok(new
            {
                stations = _stationRepo.GetAll(),
                slots = _slotRepo.GetAll(),
                transformers = _transformerRepo.GetAll(),
                bookings
            });
        }

        // ── Stations ─────────────────────────────────────────────────────────────

        [HttpGet("stations")]
        public IActionResult GetStations()
        {
            return Ok(_stationRepo.GetAll());
        }

        [HttpGet("stations/{id}")]
        public IActionResult GetStation(string id)
        {
            var st = _stationRepo.GetById(id);
            if (st == null) return NotFound(new { error = "Station not found." });
            return Ok(st);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("stations")]
        public IActionResult CreateStation([FromBody] Station station)
        {
            if (string.IsNullOrWhiteSpace(station.Id))
            {
                station.Id = "station-" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString("x");
            }
            station.CreatedAt = DateTime.UtcNow;
            _stationRepo.Insert(station);
            return Ok(station);
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("stations/{id}")]
        public IActionResult UpdateStation(string id, [FromBody] Station station)
        {
            station.Id = id;
            _stationRepo.Update(station);
            return Ok(station);
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("stations/{id}")]
        public IActionResult DeleteStation(string id)
        {
            _stationRepo.Delete(id);
            return Ok(new { success = true });
        }

        // ── Slots ────────────────────────────────────────────────────────────────

        [HttpGet("slots")]
        public IActionResult GetSlots()
        {
            return Ok(_slotRepo.GetAll());
        }

        [HttpGet("slots/station/{stationId}")]
        public IActionResult GetSlotsByStation(string stationId)
        {
            return Ok(_slotRepo.GetByStationId(stationId));
        }

        [HttpGet("slots/{id}")]
        public IActionResult GetSlot(string id)
        {
            var slot = _slotRepo.GetById(id);
            if (slot == null) return NotFound(new { error = "Slot not found." });
            return Ok(slot);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("slots")]
        public IActionResult CreateSlot([FromBody] ChargingSlot slot)
        {
            if (string.IsNullOrWhiteSpace(slot.Id))
            {
                slot.Id = "slot-" + slot.StationId + "-" + (slot.SlotNumber < 10 ? "0" + slot.SlotNumber : slot.SlotNumber.ToString());
            }
            slot.CreatedAt = DateTime.UtcNow;
            _slotRepo.Insert(slot);
            return Ok(slot);
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("slots/{id}")]
        public IActionResult UpdateSlot(string id, [FromBody] ChargingSlot slot)
        {
            slot.Id = id;
            _slotRepo.Update(slot);
            return Ok(slot);
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("slots/{id}")]
        public IActionResult DeleteSlot(string id)
        {
            _slotRepo.Delete(id);
            return Ok(new { success = true });
        }

        // ── Transformers ─────────────────────────────────────────────────────────

        [HttpGet("transformers")]
        public IActionResult GetTransformers()
        {
            return Ok(_transformerRepo.GetAll());
        }

        [HttpGet("transformers/{id}")]
        public IActionResult GetTransformer(string id)
        {
            var t = _transformerRepo.GetById(id);
            if (t == null) return NotFound(new { error = "Transformer not found." });
            return Ok(t);
        }

        public class UpdateLoadRequest { public double LoadKw { get; set; } }

        [Authorize(Roles = "Admin")]
        [HttpPut("transformers/{id}/load")]
        public IActionResult UpdateTransformerLoad(string id, [FromBody] UpdateLoadRequest req)
        {
            _transformerRepo.UpdateLoad(id, req.LoadKw);
            return Ok(new { success = true, load = req.LoadKw });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("transformers/reset")]
        public IActionResult ResetTransformerLoads()
        {
            _transformerRepo.ResetLoads(40.0);
            return Ok(new { success = true });
        }

        // ── Bookings ─────────────────────────────────────────────────────────────

        [Authorize]
        [HttpGet("bookings")]
        public IActionResult GetBookings()
        {
            if (User.IsInRole("Admin"))
            {
                return Ok(_bookingRepo.GetAll());
            }
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            return Ok(_bookingRepo.GetByUserId(userId));
        }

        [Authorize]
        [HttpGet("bookings/user/{userId}")]
        public IActionResult GetBookingsByUser(string userId)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!User.IsInRole("Admin") && currentUserId != userId)
            {
                return Forbid();
            }
            return Ok(_bookingRepo.GetByUserId(userId));
        }

        [Authorize]
        [HttpGet("bookings/{id}")]
        public IActionResult GetBooking(string id)
        {
            var b = _bookingRepo.GetById(id);
            if (b == null) return NotFound(new { error = "Booking not found." });
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!User.IsInRole("Admin") && b.UserId != currentUserId)
            {
                return Forbid();
            }
            return Ok(b);
        }

        [Authorize]
        [HttpPost("bookings")]
        public IActionResult CreateBooking([FromBody] Booking booking)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrEmpty(currentUserId) && !User.IsInRole("Admin"))
            {
                booking.UserId = currentUserId;
            }
            try
            {
                var created = _bookingRepo.CreateBooking(booking);
                return Ok(created);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { error = ex.Message });
            }
        }

        [Authorize]
        [HttpPost("bookings/{id}/cancel")]
        public IActionResult CancelBooking(string id)
        {
            var existing = _bookingRepo.GetById(id);
            if (existing == null) return NotFound(new { error = "Booking not found." });
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!User.IsInRole("Admin") && existing.UserId != currentUserId)
            {
                return Forbid();
            }
            bool ok = _bookingRepo.CancelBooking(id);
            if (!ok) return BadRequest(new { error = "Booking could not be cancelled." });
            return Ok(new { success = true });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("bookings/{id}/complete")]
        public IActionResult CompleteBooking(string id)
        {
            bool ok = _bookingRepo.CompleteBooking(id);
            if (!ok) return BadRequest(new { error = "Booking could not be completed." });
            return Ok(new { success = true });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("bookings/purge")]
        public IActionResult PurgeBookings()
        {
            _bookingRepo.PurgeHistoricBookings();
            return Ok(new { success = true });
        }

        // ── Intelligent Allocation ───────────────────────────────────────────────

        [HttpPost("allocation/evaluate")]
        public IActionResult EvaluateAllocation([FromBody] AllocationRequest req)
        {
            var result = _allocationService.Evaluate(req);
            return Ok(result);
        }

        // ── Users & Auth ─────────────────────────────────────────────────────────

        public class LoginRequest { public string Email { get; set; } = string.Empty; public string Password { get; set; } = string.Empty; }

        private static object SanitizeUser(AppUser u) => new
        {
            id = u.Id,
            fullName = u.FullName,
            email = u.Email,
            phone = u.Phone,
            role = u.Role,
            vehicleModel = u.VehicleModel,
            vehiclePlate = u.VehiclePlate,
            batteryCapacity = u.BatteryCapacity,
            registeredAt = u.RegisteredAt,
            isActive = u.IsActive
        };

        [HttpPost("auth/login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest req)
        {
            var user = _userRepo.Authenticate(req.Email, req.Password);
            if (user == null)
            {
                return Ok(new { success = false, error = "Invalid email or password." });
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Name, user.FullName),
                new(ClaimTypes.Role, string.IsNullOrWhiteSpace(user.Role) ? "User" : user.Role)
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties { IsPersistent = false });

            return Ok(new { success = true, user = SanitizeUser(user) });
        }

        [HttpPost("auth/logout")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Ok(new { success = true });
        }

        [HttpPost("auth/register")]
        public IActionResult Register([FromBody] AppUser user)
        {
            user.Role = "User"; // Prevent self-elevation to Admin
            bool created = _userRepo.Register(user);
            if (!created)
            {
                return Ok(new { success = false, error = "An account with this email already exists." });
            }
            var fresh = _userRepo.GetByEmail(user.Email);
            return Ok(new { success = true, user = fresh != null ? SanitizeUser(fresh) : null });
        }

        [Authorize]
        [HttpGet("auth/user/{id}")]
        public IActionResult GetUser(string id)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!User.IsInRole("Admin") && currentUserId != id)
            {
                return Forbid();
            }
            var user = _userRepo.GetById(id);
            if (user == null) return NotFound(new { error = "User not found." });
            return Ok(SanitizeUser(user));
        }

        [Authorize]
        [HttpPut("auth/user")]
        public IActionResult UpdateUser([FromBody] AppUser user)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!User.IsInRole("Admin") && currentUserId != user.Id)
            {
                return Forbid();
            }
            _userRepo.Update(user);
            return Ok(new { success = true });
        }

        // ── Settings ─────────────────────────────────────────────────────────────

        [HttpGet("settings")]
        public IActionResult GetSettings()
        {
            return Ok(_settingsRepo.GetAllSettings());
        }

        public class SettingPair { public string Key { get; set; } = string.Empty; public string Value { get; set; } = string.Empty; }

        [Authorize(Roles = "Admin")]
        [HttpPost("settings")]
        public IActionResult SaveSetting([FromBody] SettingPair pair)
        {
            _settingsRepo.SaveSetting(pair.Key, pair.Value);
            return Ok(new { success = true });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("settings/reset-database")]
        public IActionResult ResetDatabase()
        {
            string connStr = _configuration.GetConnectionString("DefaultConnection")!;
            DatabaseInitializer.Initialize(connStr);
            return Ok(new { success = true });
        }
    }
}

