namespace EVChargingGrid.Models
{
    /// <summary>
    /// Represents a physical EV charging station in the grid.
    /// </summary>
    public class Station
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public double Latitude { get; set; }
        public double Longitude { get; set; }

        // Slot counts
        public int TotalSlots { get; set; }
        public int FastChargerCount { get; set; }
        public int NormalChargerCount { get; set; }

        // Grid / Transformer linkage
        public string TransformerId { get; set; } = string.Empty;

        // Simulated real-time metrics (stored in localStorage on client side)
        public double CurrentLoadKw { get; set; }
        public double MaxCapacityKw { get; set; }

        // Station status: "Active" | "Offline" | "Maintenance"
        public string Status { get; set; } = "Active";

        // Optional descriptive info shown on the station card
        public string Description { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
