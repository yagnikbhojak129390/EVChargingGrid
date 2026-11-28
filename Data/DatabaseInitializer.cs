using Microsoft.Data.SqlClient;

namespace EVChargingGrid.Data
{
    /// <summary>
    /// Initializes Microsoft SQL Server / LocalDB database, tables, and seed data via pure ADO.NET.
    /// Uses SqlConnection and SqlCommand to execute DDL and DML statements.
    /// </summary>
    public static class DatabaseInitializer
    {
        public static void Initialize(string connectionString)
        {
            // 1. Ensure the Database exists by connecting to 'master'
            var builder = new SqlConnectionStringBuilder(connectionString);
            string targetDatabase = builder.InitialCatalog;

            builder.InitialCatalog = "master";
            string masterConnectionString = builder.ConnectionString;

            using (var masterConn = new SqlConnection(masterConnectionString))
            {
                masterConn.Open();
                string checkDbSql = $@"
                    IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'{targetDatabase}')
                    BEGIN
                        CREATE DATABASE [{targetDatabase}];
                    END";

                using var cmd = new SqlCommand(checkDbSql, masterConn);
                cmd.ExecuteNonQuery();
            }

            // 2. Connect to target database and create tables & seed rows
            using (var conn = new SqlConnection(connectionString))
            {
                conn.Open();

                string createTablesSql = @"
                    IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Transformers' AND xtype='U')
                    BEGIN
                        CREATE TABLE Transformers (
                            Id NVARCHAR(50) PRIMARY KEY,
                            Name NVARCHAR(100) NOT NULL,
                            CapacityKw FLOAT NOT NULL,
                            CurrentLoadKw FLOAT NOT NULL,
                            Status NVARCHAR(50) NOT NULL,
                            Location NVARCHAR(200) NOT NULL,
                            WarningThresholdPercent INT NOT NULL DEFAULT 80,
                            CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
                        );
                    END;

                    IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Stations' AND xtype='U')
                    BEGIN
                        CREATE TABLE Stations (
                            Id NVARCHAR(50) PRIMARY KEY,
                            Name NVARCHAR(100) NOT NULL,
                            Location NVARCHAR(200) NOT NULL,
                            Address NVARCHAR(300) NOT NULL,
                            Latitude FLOAT NOT NULL DEFAULT 0,
                            Longitude FLOAT NOT NULL DEFAULT 0,
                            TotalSlots INT NOT NULL,
                            FastChargerCount INT NOT NULL,
                            NormalChargerCount INT NOT NULL,
                            TransformerId NVARCHAR(50) NOT NULL REFERENCES Transformers(Id),
                            CurrentLoadKw FLOAT NOT NULL,
                            MaxCapacityKw FLOAT NOT NULL,
                            Status NVARCHAR(50) NOT NULL,
                            Description NVARCHAR(MAX) NULL,
                            ImageUrl NVARCHAR(500) NULL,
                            CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
                        );
                    END;

                    IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='ChargingSlots' AND xtype='U')
                    BEGIN
                        CREATE TABLE ChargingSlots (
                            Id NVARCHAR(50) PRIMARY KEY,
                            StationId NVARCHAR(50) NOT NULL REFERENCES Stations(Id) ON DELETE CASCADE,
                            SlotNumber INT NOT NULL,
                            ChargerType NVARCHAR(50) NOT NULL,
                            PowerKw FLOAT NOT NULL,
                            Status NVARCHAR(50) NOT NULL,
                            ConnectorType NVARCHAR(50) NOT NULL,
                            ActiveBookingId NVARCHAR(50) NULL,
                            CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
                        );
                    END;

                    IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Users' AND xtype='U')
                    BEGIN
                        CREATE TABLE Users (
                            Id NVARCHAR(50) PRIMARY KEY,
                            FullName NVARCHAR(100) NOT NULL,
                            Email NVARCHAR(150) NOT NULL UNIQUE,
                            Password NVARCHAR(200) NOT NULL,
                            Phone NVARCHAR(50) NULL,
                            Role NVARCHAR(50) NOT NULL,
                            VehicleModel NVARCHAR(100) NULL,
                            VehiclePlate NVARCHAR(50) NULL,
                            BatteryCapacity FLOAT NOT NULL DEFAULT 40.0,
                            RegisteredAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
                            IsActive BIT NOT NULL DEFAULT 1
                        );
                    END;

                    IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Bookings' AND xtype='U')
                    BEGIN
                        CREATE TABLE Bookings (
                            Id NVARCHAR(50) PRIMARY KEY,
                            UserId NVARCHAR(50) NOT NULL REFERENCES Users(Id),
                            StationId NVARCHAR(50) NOT NULL REFERENCES Stations(Id),
                            SlotId NVARCHAR(50) NOT NULL REFERENCES ChargingSlots(Id),
                            StationName NVARCHAR(100) NOT NULL,
                            SlotLabel NVARCHAR(50) NOT NULL,
                            ChargerType NVARCHAR(50) NOT NULL,
                            PowerKw FLOAT NOT NULL,
                            ScheduledStart DATETIME2 NOT NULL,
                            ScheduledEnd DATETIME2 NOT NULL,
                            DurationMinutes INT NOT NULL,
                            EstimatedEnergyKwh FLOAT NOT NULL,
                            Status NVARCHAR(50) NOT NULL,
                            VehicleModel NVARCHAR(100) NULL,
                            VehiclePlate NVARCHAR(50) NULL,
                            CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
                        );
                    END;

                    IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='SystemSettings' AND xtype='U')
                    BEGIN
                        CREATE TABLE SystemSettings (
                            KeyName NVARCHAR(50) PRIMARY KEY,
                            KeyValue NVARCHAR(200) NOT NULL
                        );
                    END;
                ";

                using (var cmd = new SqlCommand(createTablesSql, conn))
                {
                    cmd.ExecuteNonQuery();
                }

                // 3. Seed Default Data if empty
                SeedData(conn);
            }
        }

        private static void SeedData(SqlConnection conn)
        {
            // Seed Transformers
            using (var checkCmd = new SqlCommand("SELECT COUNT(*) FROM Transformers;", conn))
            {
                int count = (int)checkCmd.ExecuteScalar();
                if (count == 0)
                {
                    string seedTransformers = @"
                        INSERT INTO Transformers (Id, Name, CapacityKw, CurrentLoadKw, Status, Location, WarningThresholdPercent)
                        VALUES 
                        ('transformer-001', 'Substation T-01 (Sector 4)', 200.0, 72.0, 'Healthy', 'Sector 4 Distribution Node', 80),
                        ('transformer-002', 'Substation T-02 (Commercial Hub)', 150.0, 108.0, 'Warning', 'Tech Park Substation', 75),
                        ('transformer-003', 'Substation T-03 (Highway Ring)', 300.0, 95.0, 'Healthy', 'Outer Ring Road Substation', 85);
                    ";
                    using var cmd = new SqlCommand(seedTransformers, conn);
                    cmd.ExecuteNonQuery();
                }
            }

            // Seed Stations
            using (var checkCmd = new SqlCommand("SELECT COUNT(*) FROM Stations;", conn))
            {
                int count = (int)checkCmd.ExecuteScalar();
                if (count == 0)
                {
                    string seedStations = @"
                        INSERT INTO Stations (Id, Name, Location, Address, Latitude, Longitude, TotalSlots, FastChargerCount, NormalChargerCount, TransformerId, CurrentLoadKw, MaxCapacityKw, Status, Description)
                        VALUES 
                        ('station-001', 'Greenfield Hub', 'Greenfield District, Sector 4', '12 Greenfield Avenue, Sector 4', 28.6139, 77.2090, 6, 2, 4, 'transformer-001', 48.5, 120.0, 'Active', 'A modern urban charging hub located near the Greenfield commercial district. Covered parking, CCTV, and 24/7 access.'),
                        ('station-002', 'Eastpark Charge Point', 'East Industrial Zone, Phase 1', '45 Industrial Corridor, Phase 1', 28.6280, 77.2789, 4, 2, 2, 'transformer-002', 68.0, 100.0, 'Active', 'High-speed charging facility catering to fleet vehicles and daily commuters. High reliability substation link.'),
                        ('station-003', 'Metro Central Charging Bay', 'Central Metro Station Parking, P2', 'Platform 2 Parking Level, Metro Central', 28.6328, 77.2197, 8, 4, 4, 'transformer-003', 75.0, 150.0, 'Active', 'Multilevel metro station charging hub with priority bays, automated slot allocations, and rest lounges.');
                    ";
                    using var cmd = new SqlCommand(seedStations, conn);
                    cmd.ExecuteNonQuery();
                }
            }

            // Seed Slots
            using (var checkCmd = new SqlCommand("SELECT COUNT(*) FROM ChargingSlots;", conn))
            {
                int count = (int)checkCmd.ExecuteScalar();
                if (count == 0)
                {
                    string seedSlots = @"
                        INSERT INTO ChargingSlots (Id, StationId, SlotNumber, ChargerType, PowerKw, Status, ConnectorType, ActiveBookingId)
                        VALUES
                        ('slot-001-01', 'station-001', 1, 'Fast', 50.0, 'Available', 'CCS', NULL),
                        ('slot-001-02', 'station-001', 2, 'Fast', 50.0, 'Occupied', 'CCS', 'BK-54910'),
                        ('slot-001-03', 'station-001', 3, 'Normal', 11.0, 'Available', 'Type2', NULL),
                        ('slot-001-04', 'station-001', 4, 'Normal', 11.0, 'Available', 'Type2', NULL),
                        ('slot-001-05', 'station-001', 5, 'Normal', 7.4, 'Available', 'Type2', NULL),
                        ('slot-001-06', 'station-001', 6, 'Normal', 7.4, 'Available', 'Type2', NULL),

                        ('slot-002-01', 'station-002', 1, 'Fast', 60.0, 'Available', 'CCS', NULL),
                        ('slot-002-02', 'station-002', 2, 'Fast', 60.0, 'Available', 'CHAdeMO', NULL),
                        ('slot-002-03', 'station-002', 3, 'Normal', 11.0, 'Available', 'Type2', NULL),
                        ('slot-002-04', 'station-002', 4, 'Normal', 11.0, 'Occupied', 'Type2', NULL),

                        ('slot-003-01', 'station-003', 1, 'Fast', 50.0, 'Available', 'CCS', NULL),
                        ('slot-003-02', 'station-003', 2, 'Fast', 50.0, 'Available', 'CCS', NULL),
                        ('slot-003-03', 'station-003', 3, 'Fast', 50.0, 'Available', 'CHAdeMO', NULL),
                        ('slot-003-04', 'station-003', 4, 'Fast', 50.0, 'Available', 'CCS', NULL),
                        ('slot-003-05', 'station-003', 5, 'Normal', 22.0, 'Available', 'Type2', NULL),
                        ('slot-003-06', 'station-003', 6, 'Normal', 22.0, 'Available', 'Type2', NULL),
                        ('slot-003-07', 'station-003', 7, 'Normal', 11.0, 'Available', 'Type2', NULL),
                        ('slot-003-08', 'station-003', 8, 'Normal', 11.0, 'Available', 'Type2', NULL);
                    ";
                    using var cmd = new SqlCommand(seedSlots, conn);
                    cmd.ExecuteNonQuery();
                }
            }

            // Seed Users
            using (var checkCmd = new SqlCommand("SELECT COUNT(*) FROM Users;", conn))
            {
                int count = (int)checkCmd.ExecuteScalar();
                if (count == 0)
                {
                    string seedUsers = @"
                        INSERT INTO Users (Id, FullName, Email, Password, Phone, Role, VehicleModel, VehiclePlate, BatteryCapacity)
                        VALUES
                        ('admin-01', 'System Administrator', 'admin@evgrid.local', 'Admin@123', '+91 99999 00001', 'Admin', 'Tesla Model 3', 'DL 01 AD 0001', 60.0),
                        ('user-demo-01', 'Alex Morgan', 'driver@evgrid.local', 'Driver@123', '+91 98765 43210', 'User', 'Tata Nexon EV', 'DL 01 EV 8899', 40.5);
                    ";
                    using var cmd = new SqlCommand(seedUsers, conn);
                    cmd.ExecuteNonQuery();
                }
            }

            // Seed Bookings
            using (var checkCmd = new SqlCommand("SELECT COUNT(*) FROM Bookings;", conn))
            {
                int count = (int)checkCmd.ExecuteScalar();
                if (count == 0)
                {
                    string seedBookings = @"
                        INSERT INTO Bookings (Id, UserId, StationId, SlotId, StationName, SlotLabel, ChargerType, PowerKw, ScheduledStart, ScheduledEnd, DurationMinutes, EstimatedEnergyKwh, Status, VehicleModel, VehiclePlate)
                        VALUES
                        ('BK-54910', 'user-demo-01', 'station-001', 'slot-001-02', 'Greenfield Hub', 'Slot #2', 'Fast', 50.0, DATEADD(hour, 1, SYSUTCDATETIME()), DATEADD(hour, 2, SYSUTCDATETIME()), 60, 35.0, 'Confirmed', 'Tata Nexon EV', 'DL 01 EV 8899'),
                        ('BK-23108', 'user-demo-01', 'station-002', 'slot-002-04', 'Eastpark Charge Point', 'Slot #4', 'Normal', 11.0, DATEADD(day, -1, SYSUTCDATETIME()), DATEADD(hour, -23, SYSUTCDATETIME()), 60, 11.0, 'Completed', 'Tata Nexon EV', 'DL 01 EV 8899');
                    ";
                    using var cmd = new SqlCommand(seedBookings, conn);
                    cmd.ExecuteNonQuery();
                }
            }

            // Seed SystemSettings
            using (var checkCmd = new SqlCommand("SELECT COUNT(*) FROM SystemSettings;", conn))
            {
                int count = (int)checkCmd.ExecuteScalar();
                if (count == 0)
                {
                    string seedSettings = @"
                        INSERT INTO SystemSettings (KeyName, KeyValue)
                        VALUES
                        ('WeightGridHeadroom', '40'),
                        ('WeightChargerSpeed', '30'),
                        ('WeightStationAvailability', '30'),
                        ('OverloadWarningThreshold', '80'),
                        ('CriticalCutoffThreshold', '95');
                    ";
                    using var cmd = new SqlCommand(seedSettings, conn);
                    cmd.ExecuteNonQuery();
                }
            }
        }
    }
}

