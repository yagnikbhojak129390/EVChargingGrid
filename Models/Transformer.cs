namespace EVChargingGrid.Models
{
    /// <summary>
    /// Represents an electrical transformer connected to one or more stations.
    /// </summary>
    public class Transformer
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;

        // Total capacity in kVA / kW
        public double CapacityKw { get; set; }

        // Simulated current load
        public double CurrentLoadKw { get; set; }

        // "Healthy" | "Warning" | "Overloaded" | "Offline"
        public string Status { get; set; } = "Healthy";

        public string Location { get; set; } = string.Empty;

        // Which station this transformer primarily serves
        public string ConnectedStationId { get; set; } = string.Empty;

        // Alert threshold as percentage (e.g. 80 = warn at 80% capacity)
        public int WarningThresholdPercent { get; set; } = 80;

        public double LoadPercent => CapacityKw > 0
            ? Math.Round((CurrentLoadKw / CapacityKw) * 100, 1)
            : 0;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
