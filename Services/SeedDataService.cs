using EVChargingGrid.Models;

namespace EVChargingGrid.Services
{
    /// <summary>
    /// Concrete implementation of ISeedDataService.
    /// Returns realistic, structured demo data for three charging stations,
    /// their slots, and their transformers.
    /// </summary>
    public class SeedDataService : ISeedDataService
    {
        public IEnumerable<Station> GetDefaultStations()
        {
            return new List<Station>
            {
                new Station
                {
                    Id = "station-001",
                    Name = "Greenfield Hub",
                    Location = "Greenfield District, Sector 4",
                    Address = "12 Greenfield Avenue, Sector 4",
                    Latitude = 28.6139,
                    Longitude = 77.2090,
                    TotalSlots = 6,
                    FastChargerCount = 2,
                    NormalChargerCount = 4,
                    TransformerId = "transformer-001",
                    CurrentLoadKw = 48.5,
                    MaxCapacityKw = 120.0,
                    Status = "Active",
                    Description = "A modern urban charging hub located near the Greenfield commercial district. Covered parking, CCTV, and 24/7 access."
                },
                new Station
                {
                    Id = "station-002",
                    Name = "Eastpark Charge Point",
                    Location = "Eastpark Business Zone",
                    Address = "7 Commerce Road, Eastpark",
                    Latitude = 28.6200,
                    Longitude = 77.2250,
                    TotalSlots = 8,
                    FastChargerCount = 3,
                    NormalChargerCount = 5,
                    TransformerId = "transformer-002",
                    CurrentLoadKw = 91.0,
                    MaxCapacityKw = 160.0,
                    Status = "Active",
                    Description = "High-capacity station serving the Eastpark business and retail corridor. Includes both fast DC chargers and standard AC units."
                },
                new Station
                {
                    Id = "station-003",
                    Name = "Westside Depot",
                    Location = "Westside Industrial Area",
                    Address = "3 Industrial Road, Westside",
                    Latitude = 28.6050,
                    Longitude = 77.1900,
                    TotalSlots = 4,
                    FastChargerCount = 1,
                    NormalChargerCount = 3,
                    TransformerId = "transformer-003",
                    CurrentLoadKw = 15.0,
                    MaxCapacityKw = 80.0,
                    Status = "Active",
                    Description = "Compact depot station designed for fleet and industrial users in the Westside zone. Available 24 hours."
                },
                new Station
                {
                    Id = "station-004",
                    Name = "Northgate Transit Hub",
                    Location = "Northgate Transit Terminal",
                    Address = "88 North Expressway, Gate 3",
                    Latitude = 28.6420,
                    Longitude = 77.2180,
                    TotalSlots = 6,
                    FastChargerCount = 3,
                    NormalChargerCount = 3,
                    TransformerId = "transformer-004",
                    CurrentLoadKw = 62.0,
                    MaxCapacityKw = 140.0,
                    Status = "Active",
                    Description = "High-speed commuter transit hub located near the northern express corridor with ultra-fast DC fast chargers."
                },
                new Station
                {
                    Id = "station-005",
                    Name = "Metro Central Plaza",
                    Location = "Central Metro Concourse",
                    Address = "101 Metro Plaza, Underground Level 1",
                    Latitude = 28.6120,
                    Longitude = 77.2310,
                    TotalSlots = 6,
                    FastChargerCount = 2,
                    NormalChargerCount = 4,
                    TransformerId = "transformer-001",
                    CurrentLoadKw = 42.0,
                    MaxCapacityKw = 110.0,
                    Status = "Active",
                    Description = "Convenient underground parking charging hub serving city commuters, shoppers, and downtown visitors."
                },
                new Station
                {
                    Id = "station-006",
                    Name = "Southside Tech Park",
                    Location = "Silicon Enclave, South Zone",
                    Address = "45 Innovation Way, Tech Park 2",
                    Latitude = 28.5920,
                    Longitude = 77.2160,
                    TotalSlots = 8,
                    FastChargerCount = 4,
                    NormalChargerCount = 4,
                    TransformerId = "transformer-005",
                    CurrentLoadKw = 78.5,
                    MaxCapacityKw = 180.0,
                    Status = "Active",
                    Description = "Corporate campus charging facility featuring solar canopy integration and dual-gun high power chargers."
                },
                new Station
                {
                    Id = "station-007",
                    Name = "Airport Gateway Terminal",
                    Location = "Terminal 3 Access Road",
                    Address = "Airport Boulevard, Terminal 3 East",
                    Latitude = 28.5560,
                    Longitude = 77.1000,
                    TotalSlots = 8,
                    FastChargerCount = 4,
                    NormalChargerCount = 4,
                    TransformerId = "transformer-006",
                    CurrentLoadKw = 95.0,
                    MaxCapacityKw = 200.0,
                    Status = "Active",
                    Description = "Flagship rapid charging station with high throughput turnaround for airport travelers, commercial shuttles, and EV fleets."
                }
            };
        }

        public IEnumerable<ChargingSlot> GetDefaultSlots()
        {
            return new List<ChargingSlot>
            {
                // Station 001 — 6 slots
                new ChargingSlot { Id = "slot-001-01", StationId = "station-001", SlotNumber = 1, ChargerType = "Fast",   PowerKw = 50,  Status = "Available",  ConnectorType = "CCS"   },
                new ChargingSlot { Id = "slot-001-02", StationId = "station-001", SlotNumber = 2, ChargerType = "Fast",   PowerKw = 50,  Status = "Occupied",   ConnectorType = "CCS"   },
                new ChargingSlot { Id = "slot-001-03", StationId = "station-001", SlotNumber = 3, ChargerType = "Normal", PowerKw = 7.4, Status = "Available",  ConnectorType = "Type2" },
                new ChargingSlot { Id = "slot-001-04", StationId = "station-001", SlotNumber = 4, ChargerType = "Normal", PowerKw = 7.4, Status = "Available",  ConnectorType = "Type2" },
                new ChargingSlot { Id = "slot-001-05", StationId = "station-001", SlotNumber = 5, ChargerType = "Normal", PowerKw = 11,  Status = "Available",  ConnectorType = "Type2" },
                new ChargingSlot { Id = "slot-001-06", StationId = "station-001", SlotNumber = 6, ChargerType = "Normal", PowerKw = 11,  Status = "Offline",    ConnectorType = "Type2" },

                // Station 002 — 8 slots
                new ChargingSlot { Id = "slot-002-01", StationId = "station-002", SlotNumber = 1, ChargerType = "Fast",   PowerKw = 50,  Status = "Occupied",   ConnectorType = "CCS"      },
                new ChargingSlot { Id = "slot-002-02", StationId = "station-002", SlotNumber = 2, ChargerType = "Fast",   PowerKw = 50,  Status = "Occupied",   ConnectorType = "CCS"      },
                new ChargingSlot { Id = "slot-002-03", StationId = "station-002", SlotNumber = 3, ChargerType = "Fast",   PowerKw = 50,  Status = "Available",  ConnectorType = "CHAdeMO"  },
                new ChargingSlot { Id = "slot-002-04", StationId = "station-002", SlotNumber = 4, ChargerType = "Normal", PowerKw = 11,  Status = "Available",  ConnectorType = "Type2"    },
                new ChargingSlot { Id = "slot-002-05", StationId = "station-002", SlotNumber = 5, ChargerType = "Normal", PowerKw = 11,  Status = "Reserved",   ConnectorType = "Type2"    },
                new ChargingSlot { Id = "slot-002-06", StationId = "station-002", SlotNumber = 6, ChargerType = "Normal", PowerKw = 7.4, Status = "Available",  ConnectorType = "Type2"    },
                new ChargingSlot { Id = "slot-002-07", StationId = "station-002", SlotNumber = 7, ChargerType = "Normal", PowerKw = 7.4, Status = "Available",  ConnectorType = "Type2"    },
                new ChargingSlot { Id = "slot-002-08", StationId = "station-002", SlotNumber = 8, ChargerType = "Normal", PowerKw = 7.4, Status = "Offline",    ConnectorType = "Type2"    },

                // Station 003 — 4 slots
                new ChargingSlot { Id = "slot-003-01", StationId = "station-003", SlotNumber = 1, ChargerType = "Fast",   PowerKw = 50,  Status = "Available",  ConnectorType = "CCS"   },
                new ChargingSlot { Id = "slot-003-02", StationId = "station-003", SlotNumber = 2, ChargerType = "Normal", PowerKw = 7.4, Status = "Available",  ConnectorType = "Type2" },
                new ChargingSlot { Id = "slot-003-03", StationId = "station-003", SlotNumber = 3, ChargerType = "Normal", PowerKw = 7.4, Status = "Available",  ConnectorType = "Type2" },
                new ChargingSlot { Id = "slot-003-04", StationId = "station-003", SlotNumber = 4, ChargerType = "Normal", PowerKw = 11,  Status = "Occupied",   ConnectorType = "Type2" },

                // Station 004 — 6 slots
                new ChargingSlot { Id = "slot-004-01", StationId = "station-004", SlotNumber = 1, ChargerType = "Fast",   PowerKw = 50,  Status = "Available",  ConnectorType = "CCS"      },
                new ChargingSlot { Id = "slot-004-02", StationId = "station-004", SlotNumber = 2, ChargerType = "Fast",   PowerKw = 50,  Status = "Occupied",   ConnectorType = "CCS"      },
                new ChargingSlot { Id = "slot-004-03", StationId = "station-004", SlotNumber = 3, ChargerType = "Fast",   PowerKw = 50,  Status = "Available",  ConnectorType = "CHAdeMO"  },
                new ChargingSlot { Id = "slot-004-04", StationId = "station-004", SlotNumber = 4, ChargerType = "Normal", PowerKw = 11,  Status = "Available",  ConnectorType = "Type2"    },
                new ChargingSlot { Id = "slot-004-05", StationId = "station-004", SlotNumber = 5, ChargerType = "Normal", PowerKw = 11,  Status = "Available",  ConnectorType = "Type2"    },
                new ChargingSlot { Id = "slot-004-06", StationId = "station-004", SlotNumber = 6, ChargerType = "Normal", PowerKw = 7.4, Status = "Available",  ConnectorType = "Type2"    },

                // Station 005 — 6 slots
                new ChargingSlot { Id = "slot-005-01", StationId = "station-005", SlotNumber = 1, ChargerType = "Fast",   PowerKw = 50,  Status = "Available",  ConnectorType = "CCS"      },
                new ChargingSlot { Id = "slot-005-02", StationId = "station-005", SlotNumber = 2, ChargerType = "Fast",   PowerKw = 50,  Status = "Available",  ConnectorType = "CCS"      },
                new ChargingSlot { Id = "slot-005-03", StationId = "station-005", SlotNumber = 3, ChargerType = "Normal", PowerKw = 11,  Status = "Available",  ConnectorType = "Type2"    },
                new ChargingSlot { Id = "slot-005-04", StationId = "station-005", SlotNumber = 4, ChargerType = "Normal", PowerKw = 11,  Status = "Occupied",   ConnectorType = "Type2"    },
                new ChargingSlot { Id = "slot-005-05", StationId = "station-005", SlotNumber = 5, ChargerType = "Normal", PowerKw = 7.4, Status = "Available",  ConnectorType = "Type2"    },
                new ChargingSlot { Id = "slot-005-06", StationId = "station-005", SlotNumber = 6, ChargerType = "Normal", PowerKw = 7.4, Status = "Available",  ConnectorType = "Type2"    },

                // Station 006 — 8 slots
                new ChargingSlot { Id = "slot-006-01", StationId = "station-006", SlotNumber = 1, ChargerType = "Fast",   PowerKw = 60,  Status = "Available",  ConnectorType = "CCS"      },
                new ChargingSlot { Id = "slot-006-02", StationId = "station-006", SlotNumber = 2, ChargerType = "Fast",   PowerKw = 60,  Status = "Available",  ConnectorType = "CCS"      },
                new ChargingSlot { Id = "slot-006-03", StationId = "station-006", SlotNumber = 3, ChargerType = "Fast",   PowerKw = 50,  Status = "Occupied",   ConnectorType = "CCS"      },
                new ChargingSlot { Id = "slot-006-04", StationId = "station-006", SlotNumber = 4, ChargerType = "Fast",   PowerKw = 50,  Status = "Available",  ConnectorType = "CHAdeMO"  },
                new ChargingSlot { Id = "slot-006-05", StationId = "station-006", SlotNumber = 5, ChargerType = "Normal", PowerKw = 11,  Status = "Available",  ConnectorType = "Type2"    },
                new ChargingSlot { Id = "slot-006-06", StationId = "station-006", SlotNumber = 6, ChargerType = "Normal", PowerKw = 11,  Status = "Available",  ConnectorType = "Type2"    },
                new ChargingSlot { Id = "slot-006-07", StationId = "station-006", SlotNumber = 7, ChargerType = "Normal", PowerKw = 7.4, Status = "Available",  ConnectorType = "Type2"    },
                new ChargingSlot { Id = "slot-006-08", StationId = "station-006", SlotNumber = 8, ChargerType = "Normal", PowerKw = 7.4, Status = "Available",  ConnectorType = "Type2"    },

                // Station 007 — 8 slots
                new ChargingSlot { Id = "slot-007-01", StationId = "station-007", SlotNumber = 1, ChargerType = "Fast",   PowerKw = 60,  Status = "Occupied",   ConnectorType = "CCS"      },
                new ChargingSlot { Id = "slot-007-02", StationId = "station-007", SlotNumber = 2, ChargerType = "Fast",   PowerKw = 60,  Status = "Available",  ConnectorType = "CCS"      },
                new ChargingSlot { Id = "slot-007-03", StationId = "station-007", SlotNumber = 3, ChargerType = "Fast",   PowerKw = 50,  Status = "Available",  ConnectorType = "CCS"      },
                new ChargingSlot { Id = "slot-007-04", StationId = "station-007", SlotNumber = 4, ChargerType = "Fast",   PowerKw = 50,  Status = "Available",  ConnectorType = "CHAdeMO"  },
                new ChargingSlot { Id = "slot-007-05", StationId = "station-007", SlotNumber = 5, ChargerType = "Normal", PowerKw = 11,  Status = "Available",  ConnectorType = "Type2"    },
                new ChargingSlot { Id = "slot-007-06", StationId = "station-007", SlotNumber = 6, ChargerType = "Normal", PowerKw = 11,  Status = "Available",  ConnectorType = "Type2"    },
                new ChargingSlot { Id = "slot-007-07", StationId = "station-007", SlotNumber = 7, ChargerType = "Normal", PowerKw = 11,  Status = "Occupied",   ConnectorType = "Type2"    },
                new ChargingSlot { Id = "slot-007-08", StationId = "station-007", SlotNumber = 8, ChargerType = "Normal", PowerKw = 7.4, Status = "Available",  ConnectorType = "Type2"    }
            };
        }

        public IEnumerable<Transformer> GetDefaultTransformers()
        {
            return new List<Transformer>
            {
                new Transformer
                {
                    Id = "transformer-001",
                    Name = "TRF-GF-01",
                    CapacityKw = 150.0,
                    CurrentLoadKw = 90.5,
                    Status = "Healthy",
                    ConnectedStationId = "station-001",
                    WarningThresholdPercent = 80
                },
                new Transformer
                {
                    Id = "transformer-002",
                    Name = "TRF-EP-01",
                    CapacityKw = 160.0,
                    CurrentLoadKw = 91.0,
                    Status = "Warning",
                    ConnectedStationId = "station-002",
                    WarningThresholdPercent = 80
                },
                new Transformer
                {
                    Id = "transformer-003",
                    Name = "TRF-WS-01",
                    CapacityKw = 80.0,
                    CurrentLoadKw = 15.0,
                    Status = "Healthy",
                    ConnectedStationId = "station-003",
                    WarningThresholdPercent = 80
                },
                new Transformer
                {
                    Id = "transformer-004",
                    Name = "TRF-NG-01",
                    CapacityKw = 160.0,
                    CurrentLoadKw = 62.0,
                    Status = "Healthy",
                    ConnectedStationId = "station-004",
                    WarningThresholdPercent = 80
                },
                new Transformer
                {
                    Id = "transformer-005",
                    Name = "TRF-ST-01",
                    CapacityKw = 200.0,
                    CurrentLoadKw = 78.5,
                    Status = "Healthy",
                    ConnectedStationId = "station-006",
                    WarningThresholdPercent = 80
                },
                new Transformer
                {
                    Id = "transformer-006",
                    Name = "TRF-AP-01",
                    CapacityKw = 240.0,
                    CurrentLoadKw = 95.0,
                    Status = "Healthy",
                    ConnectedStationId = "station-007",
                    WarningThresholdPercent = 80
                }
            };
        }

        public AppUser GetAdminUser()
        {
            return new AppUser
            {
                Id = "user-admin-001",
                FullName = "System Administrator",
                Email = "admin@evgrid.local",
                Password = "Admin@123",
                Role = "Admin",
                IsActive = true,
                RegisteredAt = DateTime.UtcNow
            };
        }
    }
}
