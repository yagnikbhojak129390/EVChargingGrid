using EVChargingGrid.Data;
using EVChargingGrid.Models;

namespace EVChargingGrid.Services
{
    public class AllocationRequest
    {
        public string? StationId { get; set; }
        public string ChargerType { get; set; } = "Fast";
        public int DurationMinutes { get; set; } = 60;
        public DateTime? ScheduledStart { get; set; }
        public DateTime? ScheduledEnd { get; set; }
        public string? VehicleModel { get; set; }
        public string? VehiclePlate { get; set; }
    }

    public class AllocationCandidate
    {
        public Station Station { get; set; } = new();
        public ChargingSlot Slot { get; set; } = new();
        public Transformer? Transformer { get; set; }
        public double CurrentLoadKw { get; set; }
        public double ProjectedLoadKw { get; set; }
        public double CapacityKw { get; set; }
        public double CurrentLoadPct { get; set; }
        public double ProjectedLoadPct { get; set; }
        public double Score { get; set; }
        public List<string> Reasons { get; set; } = new();
    }

    public class AllocationResult
    {
        public bool Success { get; set; }
        public string? Error { get; set; }
        public AllocationCandidate? Recommended { get; set; }
        public List<AllocationCandidate> AllCandidates { get; set; } = new();
    }

    public interface IAllocationService
    {
        AllocationResult Evaluate(AllocationRequest request);
    }

    public class AllocationService : IAllocationService
    {
        private readonly IStationRepository _stationRepo;
        private readonly ISlotRepository _slotRepo;
        private readonly ITransformerRepository _transformerRepo;
        private readonly ISystemSettingsRepository _settingsRepo;
        private readonly IBookingRepository _bookingRepo;

        public AllocationService(
            IStationRepository stationRepo,
            ISlotRepository slotRepo,
            ITransformerRepository transformerRepo,
            ISystemSettingsRepository settingsRepo,
            IBookingRepository bookingRepo)
        {
            _stationRepo = stationRepo;
            _slotRepo = slotRepo;
            _transformerRepo = transformerRepo;
            _settingsRepo = settingsRepo;
            _bookingRepo = bookingRepo;
        }

        public AllocationResult Evaluate(AllocationRequest req)
        {
            var stations = _stationRepo.GetAll().Where(s => s.Status == "Active").ToList();
            if (!string.IsNullOrWhiteSpace(req.StationId) && req.StationId != "all")
            {
                stations = stations.Where(s => s.Id == req.StationId).ToList();
            }

            if (stations.Count == 0)
            {
                return new AllocationResult
                {
                    Success = false,
                    Error = "No active stations found matching your criteria."
                };
            }

            // Read weights from SystemSettings
            double weightGrid = double.TryParse(_settingsRepo.GetSetting("WeightGridHeadroom", "40"), out var wg) ? wg : 40.0;
            double weightSpeed = double.TryParse(_settingsRepo.GetSetting("WeightChargerSpeed", "30"), out var ws) ? ws : 30.0;
            double weightStation = double.TryParse(_settingsRepo.GetSetting("WeightStationAvailability", "30"), out var wst) ? wst : 30.0;

            var reqStart = req.ScheduledStart ?? DateTime.UtcNow;
            var reqEnd = req.ScheduledEnd ?? reqStart.AddMinutes(req.DurationMinutes > 0 ? req.DurationMinutes : 60);
            var activeBookings = _bookingRepo.GetAll()
                .Where(b => b.Status == "Confirmed" && b.ScheduledStart < reqEnd && b.ScheduledEnd > reqStart)
                .Select(b => b.SlotId)
                .ToHashSet();

            var candidates = new List<AllocationCandidate>();

            foreach (var st in stations)
            {
                var slots = _slotRepo.GetByStationId(st.Id)
                    .Where(s => s.Status == "Available" && !activeBookings.Contains(s.Id))
                    .ToList();
                var transformer = _transformerRepo.GetById(st.TransformerId);

                double transCap = transformer?.CapacityKw ?? st.MaxCapacityKw;
                double transLoad = transformer?.CurrentLoadKw ?? st.CurrentLoadKw;

                int totalSlots = st.TotalSlots > 0 ? st.TotalSlots : 6;
                double stationAvailRatio = (double)slots.Count / totalSlots;

                foreach (var sl in slots)
                {
                    double projectedLoad = transLoad + sl.PowerKw;
                    double projectedPct = transCap > 0 ? (projectedLoad / transCap) * 100 : 0;
                    double currentPct = transCap > 0 ? (transLoad / transCap) * 100 : 0;

                    // Hard constraint: Reject if projected load crosses 95%
                    if (projectedPct > 95.0)
                    {
                        continue;
                    }

                    // Composite Score formula
                    double headroomScore = Math.Max(0, 100.0 - projectedPct) * (weightGrid / 100.0);
                    double speedScore = Math.Min(100.0, (sl.PowerKw / 50.0) * 100.0) * (weightSpeed / 100.0);
                    double stationScore = (stationAvailRatio * 100.0) * (weightStation / 100.0);

                    double totalScore = headroomScore + speedScore + stationScore;

                    // Bonus for matching requested charger speed
                    if (string.Equals(sl.ChargerType, req.ChargerType, StringComparison.OrdinalIgnoreCase))
                    {
                        totalScore += 15.0;
                    }

                    var reasons = new List<string>
                    {
                        $"Compatible charger ({sl.ChargerType} {sl.PowerKw} kW, {sl.ConnectorType})",
                        $"Slot #{sl.SlotNumber} currently available",
                        $"Transformer capacity verified ({Math.Round(transCap - projectedLoad, 1)} kW headroom available)",
                        $"Maintains grid safety within {(projectedPct < 80 ? "optimal" : "safe")} limits ({Math.Round(projectedPct, 1)}% projected load)",
                        $"Station has {slots.Count} of {totalSlots} bays free ({Math.Round(stationAvailRatio * 100)}% available)"
                    };

                    candidates.Add(new AllocationCandidate
                    {
                        Station = st,
                        Slot = sl,
                        Transformer = transformer,
                        CurrentLoadKw = Math.Round(transLoad, 1),
                        ProjectedLoadKw = Math.Round(projectedLoad, 1),
                        CapacityKw = Math.Round(transCap, 1),
                        CurrentLoadPct = Math.Round(currentPct, 1),
                        ProjectedLoadPct = Math.Round(projectedPct, 1),
                        Score = Math.Round(totalScore, 1),
                        Reasons = reasons
                    });
                }
            }

            if (candidates.Count == 0)
            {
                return new AllocationResult
                {
                    Success = false,
                    Error = "No available slots meet grid capacity constraints. Connected substation transformers are currently at high load. Please try another station or select AC Normal charging."
                };
            }

            candidates.Sort((a, b) => b.Score.CompareTo(a.Score));

            return new AllocationResult
            {
                Success = true,
                Recommended = candidates[0],
                AllCandidates = candidates
            };
        }
    }
}

