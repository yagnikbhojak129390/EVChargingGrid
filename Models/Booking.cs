namespace EVChargingGrid.Models
{
    /// <summary>
    /// Represents a charging session booking made by a user.
    /// </summary>
    public class Booking
    {
        public string Id { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string StationId { get; set; } = string.Empty;
        public string SlotId { get; set; } = string.Empty;

        // Denormalized for display (avoids extra lookups in localStorage)
        public string StationName { get; set; } = string.Empty;
        public string SlotLabel { get; set; } = string.Empty;
        public string ChargerType { get; set; } = string.Empty;
        public double PowerKw { get; set; }

        // Booking window
        public DateTime ScheduledStart { get; set; }
        public DateTime ScheduledEnd { get; set; }
        public int DurationMinutes { get; set; } = 60;

        // Estimated energy to be delivered in kWh
        public double EstimatedEnergyKwh { get; set; }

        // "Pending" | "Confirmed" | "Active" | "Completed" | "Cancelled"
        public string Status { get; set; } = "Pending";

        // Optional vehicle info
        public string VehicleModel { get; set; } = string.Empty;
        public string VehiclePlate { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
