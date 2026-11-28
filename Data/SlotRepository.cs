using System.Data;
using EVChargingGrid.Models;
using Microsoft.Data.SqlClient;

namespace EVChargingGrid.Data
{
    public interface ISlotRepository
    {
        List<ChargingSlot> GetAll();
        List<ChargingSlot> GetByStationId(string stationId);
        ChargingSlot? GetById(string id);
        void Insert(ChargingSlot slot);
        void Update(ChargingSlot slot);
        void Delete(string id);
        void UpdateStatus(string id, string status, string? activeBookingId);
    }

    public class SlotRepository : ISlotRepository
    {
        private readonly string _connectionString;

        public SlotRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("DefaultConnection not found in configuration.");
        }

        public List<ChargingSlot> GetAll()
        {
            var list = new List<ChargingSlot>();
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT * FROM ChargingSlots ORDER BY StationId, SlotNumber;", conn);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(MapSlot(reader));
            }
            return list;
        }

        public List<ChargingSlot> GetByStationId(string stationId)
        {
            var list = new List<ChargingSlot>();
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT * FROM ChargingSlots WHERE StationId = @StationId ORDER BY SlotNumber;", conn);
            cmd.Parameters.Add("@StationId", SqlDbType.NVarChar, 50).Value = stationId;

            conn.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(MapSlot(reader));
            }
            return list;
        }

        public ChargingSlot? GetById(string id)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT * FROM ChargingSlots WHERE Id = @Id;", conn);
            cmd.Parameters.Add("@Id", SqlDbType.NVarChar, 50).Value = id;

            conn.Open();
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return MapSlot(reader);
            }
            return null;
        }

        public void Insert(ChargingSlot slot)
        {
            using var conn = new SqlConnection(_connectionString);
            string sql = @"
                INSERT INTO ChargingSlots 
                (Id, StationId, SlotNumber, ChargerType, PowerKw, Status, ConnectorType, ActiveBookingId, CreatedAt)
                VALUES 
                (@Id, @StationId, @SlotNumber, @ChargerType, @PowerKw, @Status, @ConnectorType, @ActiveBookingId, @CreatedAt);
            ";

            using var cmd = new SqlCommand(sql, conn);
            AddSlotParameters(cmd, slot);

            conn.Open();
            cmd.ExecuteNonQuery();
        }

        public void Update(ChargingSlot slot)
        {
            using var conn = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE ChargingSlots SET
                    StationId = @StationId,
                    SlotNumber = @SlotNumber,
                    ChargerType = @ChargerType,
                    PowerKw = @PowerKw,
                    Status = @Status,
                    ConnectorType = @ConnectorType,
                    ActiveBookingId = @ActiveBookingId
                WHERE Id = @Id;
            ";

            using var cmd = new SqlCommand(sql, conn);
            AddSlotParameters(cmd, slot);

            conn.Open();
            cmd.ExecuteNonQuery();
        }

        public void Delete(string id)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("DELETE FROM ChargingSlots WHERE Id = @Id;", conn);
            cmd.Parameters.Add("@Id", SqlDbType.NVarChar, 50).Value = id;

            conn.Open();
            cmd.ExecuteNonQuery();
        }

        public void UpdateStatus(string id, string status, string? activeBookingId)
        {
            using var conn = new SqlConnection(_connectionString);
            string sql = "UPDATE ChargingSlots SET Status = @Status, ActiveBookingId = @ActiveBookingId WHERE Id = @Id;";
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = status;
            cmd.Parameters.Add("@ActiveBookingId", SqlDbType.NVarChar, 50).Value = (object?)activeBookingId ?? DBNull.Value;
            cmd.Parameters.Add("@Id", SqlDbType.NVarChar, 50).Value = id;

            conn.Open();
            cmd.ExecuteNonQuery();
        }

        private static void AddSlotParameters(SqlCommand cmd, ChargingSlot s)
        {
            cmd.Parameters.Add("@Id", SqlDbType.NVarChar, 50).Value = s.Id;
            cmd.Parameters.Add("@StationId", SqlDbType.NVarChar, 50).Value = s.StationId;
            cmd.Parameters.Add("@SlotNumber", SqlDbType.Int).Value = s.SlotNumber;
            cmd.Parameters.Add("@ChargerType", SqlDbType.NVarChar, 50).Value = s.ChargerType;
            cmd.Parameters.Add("@PowerKw", SqlDbType.Float).Value = s.PowerKw;
            cmd.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = s.Status;
            cmd.Parameters.Add("@ConnectorType", SqlDbType.NVarChar, 50).Value = s.ConnectorType;
            cmd.Parameters.Add("@ActiveBookingId", SqlDbType.NVarChar, 50).Value = (object?)s.ActiveBookingId ?? DBNull.Value;
            cmd.Parameters.Add("@CreatedAt", SqlDbType.DateTime2).Value = s.CreatedAt;
        }

        private static ChargingSlot MapSlot(SqlDataReader r)
        {
            return new ChargingSlot
            {
                Id = r["Id"].ToString() ?? string.Empty,
                StationId = r["StationId"].ToString() ?? string.Empty,
                SlotNumber = Convert.ToInt32(r["SlotNumber"]),
                ChargerType = r["ChargerType"].ToString() ?? "Normal",
                PowerKw = Convert.ToDouble(r["PowerKw"]),
                Status = r["Status"].ToString() ?? "Available",
                ConnectorType = r["ConnectorType"].ToString() ?? "Type2",
                ActiveBookingId = r["ActiveBookingId"] != DBNull.Value ? r["ActiveBookingId"].ToString() : null,
                CreatedAt = Convert.ToDateTime(r["CreatedAt"])
            };
        }
    }
}

