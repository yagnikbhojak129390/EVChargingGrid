namespace EVChargingGrid.Models
{
    /// <summary>
    /// Represents a single charging slot within a station.
    /// </summary>
    public class ChargingSlot
    {
        public string Id { get; set; } = string.Empty;
        public string StationId { get; set; } = string.Empty;

        // Human-readable slot number, e.g. "Slot 01"
        public int SlotNumber { get; set; }

        // "Fast" | "Normal"
        public string ChargerType { get; set; } = "Normal";

        // Power rating in kilowatts
        public double PowerKw { get; set; }

        // "Available" | "Occupied" | "Reserved" | "Offline"
        public string Status { get; set; } = "Available";

        // Connector standard: "CCS" | "CHAdeMO" | "Type2" | "NACS"
        public string ConnectorType { get; set; } = "Type2";

        // If occupied/reserved, what booking holds this slot
        public string? ActiveBookingId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
