namespace EVChargingGrid.Models.ViewModels
{
    /// <summary>
    /// ViewModel for the public landing page (Home/Index).
    /// Provides static counts/features shown in the hero and stats sections.
    /// </summary>
    public class HomeViewModel
    {
        public int TotalStations { get; set; } = 3;
        public int TotalSlots { get; set; } = 18;
        public int ActiveSessions { get; set; } = 0;   // resolved client-side from localStorage
        public string SystemStatus { get; set; } = "Operational";
    }
}
