using System.Data;
using EVChargingGrid.Models;
using Microsoft.Data.SqlClient;

namespace EVChargingGrid.Data
{
    public interface IStationRepository
    {
        List<Station> GetAll();
        Station? GetById(string id);
        void Insert(Station station);
        void Update(Station station);
        void Delete(string id);
        void UpdateLoad(string id, double currentLoadKw);
        int GetAvailableSlotCount(string stationId);
    }

    public class StationRepository : IStationRepository
    {
        private readonly string _connectionString;

        public StationRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection") 
                ?? throw new InvalidOperationException("DefaultConnection not found in configuration.");
        }

        public List<Station> GetAll()
        {
            var list = new List<Station>();
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT * FROM Stations ORDER BY Name ASC;", conn);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(MapStation(reader));
            }
            return list;
        }

        public Station? GetById(string id)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT * FROM Stations WHERE Id = @Id;", conn);
            cmd.Parameters.Add("@Id", SqlDbType.NVarChar, 50).Value = id;

            conn.Open();
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return MapStation(reader);
            }
            return null;
        }

        public void Insert(Station station)
        {
            using var conn = new SqlConnection(_connectionString);
            string sql = @"
                INSERT INTO Stations 
                (Id, Name, Location, Address, Latitude, Longitude, TotalSlots, FastChargerCount, NormalChargerCount, TransformerId, CurrentLoadKw, MaxCapacityKw, Status, Description, ImageUrl, CreatedAt)
                VALUES 
                (@Id, @Name, @Location, @Address, @Latitude, @Longitude, @TotalSlots, @FastChargerCount, @NormalChargerCount, @TransformerId, @CurrentLoadKw, @MaxCapacityKw, @Status, @Description, @ImageUrl, @CreatedAt);
            ";

            using var cmd = new SqlCommand(sql, conn);
            AddStationParameters(cmd, station);

            conn.Open();
            cmd.ExecuteNonQuery();
        }

        public void Update(Station station)
        {
            using var conn = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE Stations SET
                    Name = @Name,
                    Location = @Location,
                    Address = @Address,
                    Latitude = @Latitude,
                    Longitude = @Longitude,
                    TotalSlots = @TotalSlots,
                    FastChargerCount = @FastChargerCount,
                    NormalChargerCount = @NormalChargerCount,
                    TransformerId = @TransformerId,
                    CurrentLoadKw = @CurrentLoadKw,
                    MaxCapacityKw = @MaxCapacityKw,
                    Status = @Status,
                    Description = @Description,
                    ImageUrl = @ImageUrl
                WHERE Id = @Id;
            ";

            using var cmd = new SqlCommand(sql, conn);
            AddStationParameters(cmd, station);

            conn.Open();
            cmd.ExecuteNonQuery();
        }

        public void Delete(string id)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("DELETE FROM Stations WHERE Id = @Id;", conn);
            cmd.Parameters.Add("@Id", SqlDbType.NVarChar, 50).Value = id;

            conn.Open();
            cmd.ExecuteNonQuery();
        }

        public void UpdateLoad(string id, double currentLoadKw)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("UPDATE Stations SET CurrentLoadKw = @Load WHERE Id = @Id;", conn);
            cmd.Parameters.Add("@Load", SqlDbType.Float).Value = currentLoadKw;
            cmd.Parameters.Add("@Id", SqlDbType.NVarChar, 50).Value = id;

            conn.Open();
            cmd.ExecuteNonQuery();
        }

        public int GetAvailableSlotCount(string stationId)
        {
            using var conn = new SqlConnection(_connectionString);
            string sql = "SELECT COUNT(*) FROM ChargingSlots WHERE StationId = @StationId AND Status = 'Available';";
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@StationId", SqlDbType.NVarChar, 50).Value = stationId;

            conn.Open();
            return (int)cmd.ExecuteScalar();
        }

        private static void AddStationParameters(SqlCommand cmd, Station s)
        {
            cmd.Parameters.Add("@Id", SqlDbType.NVarChar, 50).Value = s.Id;
            cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = s.Name;
            cmd.Parameters.Add("@Location", SqlDbType.NVarChar, 200).Value = s.Location;
            cmd.Parameters.Add("@Address", SqlDbType.NVarChar, 300).Value = s.Address ?? string.Empty;
            cmd.Parameters.Add("@Latitude", SqlDbType.Float).Value = s.Latitude;
            cmd.Parameters.Add("@Longitude", SqlDbType.Float).Value = s.Longitude;
            cmd.Parameters.Add("@TotalSlots", SqlDbType.Int).Value = s.TotalSlots;
            cmd.Parameters.Add("@FastChargerCount", SqlDbType.Int).Value = s.FastChargerCount;
            cmd.Parameters.Add("@NormalChargerCount", SqlDbType.Int).Value = s.NormalChargerCount;
            cmd.Parameters.Add("@TransformerId", SqlDbType.NVarChar, 50).Value = s.TransformerId;
            cmd.Parameters.Add("@CurrentLoadKw", SqlDbType.Float).Value = s.CurrentLoadKw;
            cmd.Parameters.Add("@MaxCapacityKw", SqlDbType.Float).Value = s.MaxCapacityKw;
            cmd.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = s.Status;
            cmd.Parameters.Add("@Description", SqlDbType.NVarChar).Value = (object?)s.Description ?? DBNull.Value;
            cmd.Parameters.Add("@ImageUrl", SqlDbType.NVarChar, 500).Value = (object?)s.ImageUrl ?? DBNull.Value;
            cmd.Parameters.Add("@CreatedAt", SqlDbType.DateTime2).Value = s.CreatedAt;
        }

        private static Station MapStation(SqlDataReader r)
        {
            return new Station
            {
                Id = r["Id"].ToString() ?? string.Empty,
                Name = r["Name"].ToString() ?? string.Empty,
                Location = r["Location"].ToString() ?? string.Empty,
                Address = r["Address"].ToString() ?? string.Empty,
                Latitude = Convert.ToDouble(r["Latitude"]),
                Longitude = Convert.ToDouble(r["Longitude"]),
                TotalSlots = Convert.ToInt32(r["TotalSlots"]),
                FastChargerCount = Convert.ToInt32(r["FastChargerCount"]),
                NormalChargerCount = Convert.ToInt32(r["NormalChargerCount"]),
                TransformerId = r["TransformerId"].ToString() ?? string.Empty,
                CurrentLoadKw = Convert.ToDouble(r["CurrentLoadKw"]),
                MaxCapacityKw = Convert.ToDouble(r["MaxCapacityKw"]),
                Status = r["Status"].ToString() ?? "Active",
                Description = r["Description"] != DBNull.Value ? r["Description"].ToString() ?? string.Empty : string.Empty,
                ImageUrl = r["ImageUrl"] != DBNull.Value ? r["ImageUrl"].ToString() ?? string.Empty : string.Empty,
                CreatedAt = Convert.ToDateTime(r["CreatedAt"])
            };
        }
    }
}

