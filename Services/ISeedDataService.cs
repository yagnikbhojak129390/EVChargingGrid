using EVChargingGrid.Models;

namespace EVChargingGrid.Services
{
    /// <summary>
    /// Provides seed/default data that is serialized to JSON and used by
    /// the client-side JavaScript to initialize localStorage on first visit.
    /// No database is used — all persistence happens in the browser.
    /// </summary>
    public interface ISeedDataService
    {
        /// <summary>Returns the default list of stations.</summary>
        IEnumerable<Station> GetDefaultStations();

        /// <summary>Returns the default list of charging slots.</summary>
        IEnumerable<ChargingSlot> GetDefaultSlots();

        /// <summary>Returns the default list of transformers.</summary>
        IEnumerable<Transformer> GetDefaultTransformers();

        /// <summary>Returns the built-in demo admin account.</summary>
        AppUser GetAdminUser();
    }
}
