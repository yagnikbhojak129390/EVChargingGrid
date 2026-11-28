namespace EVChargingGrid.Models
{
    /// <summary>
    /// Represents a registered user of the system.
    /// Stored entirely in browser localStorage — no server-side persistence.
    /// </summary>
    public class AppUser
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;

        // Password is stored as a plain string for this demo/college project.
        // In a real system, this would be hashed (e.g. BCrypt).
        public string Password { get; set; } = string.Empty;

        public string Phone { get; set; } = string.Empty;

        // "User" | "Admin"
        public string Role { get; set; } = "User";

        // Preferred EV vehicle info
        public string VehicleModel { get; set; } = string.Empty;
        public string VehiclePlate { get; set; } = string.Empty;
        public double BatteryCapacity { get; set; } = 40.0;

        public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;
        public bool IsActive { get; set; } = true;
    }
}
