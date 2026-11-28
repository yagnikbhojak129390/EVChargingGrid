using System.Data;
using EVChargingGrid.Models;
using Microsoft.Data.SqlClient;

namespace EVChargingGrid.Data
{
    public interface IBookingRepository
    {
        List<Booking> GetAll();
        List<Booking> GetByUserId(string userId);
        Booking? GetById(string id);
        Booking CreateBooking(Booking booking);
        bool CancelBooking(string id);
        bool CompleteBooking(string id);
        void PurgeHistoricBookings();
    }

    public class BookingRepository : IBookingRepository
    {
        private readonly string _connectionString;

        public BookingRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("DefaultConnection not found in configuration.");
        }

        public List<Booking> GetAll()
        {
            var list = new List<Booking>();
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT * FROM Bookings ORDER BY CreatedAt DESC;", conn);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(MapBooking(reader));
            }
            return list;
        }

        public List<Booking> GetByUserId(string userId)
        {
            var list = new List<Booking>();
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT * FROM Bookings WHERE UserId = @UserId ORDER BY CreatedAt DESC;", conn);
            cmd.Parameters.Add("@UserId", SqlDbType.NVarChar, 50).Value = userId;

            conn.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(MapBooking(reader));
            }
            return list;
        }

        public Booking? GetById(string id)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT * FROM Bookings WHERE Id = @Id;", conn);
            cmd.Parameters.Add("@Id", SqlDbType.NVarChar, 50).Value = id;

            conn.Open();
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return MapBooking(reader);
            }
            return null;
        }

        public Booking CreateBooking(Booking booking)
        {
            if (string.IsNullOrWhiteSpace(booking.Id))
            {
                booking.Id = "BK-" + Random.Shared.Next(10000, 99999);
            }

            using var conn = new SqlConnection(_connectionString);
            conn.Open();
            using var transaction = conn.BeginTransaction();

            var startUtc = booking.ScheduledStart.ToUniversalTime();
            var endUtc = booking.ScheduledEnd.ToUniversalTime();
            var createdUtc = booking.CreatedAt != default
                ? booking.CreatedAt.ToUniversalTime()
                : DateTime.UtcNow;

            booking.ScheduledStart = startUtc;
            booking.ScheduledEnd = endUtc;
            booking.CreatedAt = createdUtc;

            try
            {
                // 0. Check time-window overlap for this slot to prevent double-booking
                string overlapSql = @"
                    SELECT COUNT(*) FROM Bookings WITH (UPDLOCK, HOLDLOCK)
                    WHERE SlotId = @SlotId
                      AND Status = 'Confirmed'
                      AND ScheduledStart < @ScheduledEnd
                      AND ScheduledEnd > @ScheduledStart;
                ";

                using (var checkCmd = new SqlCommand(overlapSql, conn, transaction))
                {
                    checkCmd.Parameters.Add("@SlotId", SqlDbType.NVarChar, 50).Value = booking.SlotId;
                    checkCmd.Parameters.Add("@ScheduledStart", SqlDbType.DateTime2).Value = booking.ScheduledStart;
                    checkCmd.Parameters.Add("@ScheduledEnd", SqlDbType.DateTime2).Value = booking.ScheduledEnd;
                    int conflicts = Convert.ToInt32(checkCmd.ExecuteScalar());
                    if (conflicts > 0)
                    {
                        throw new InvalidOperationException("This slot is already booked for the selected time window.");
                    }
                }

                // 1. Insert booking
                string insertSql = @"
                    INSERT INTO Bookings 
                    (Id, UserId, StationId, SlotId, StationName, SlotLabel, ChargerType, PowerKw, ScheduledStart, ScheduledEnd, DurationMinutes, EstimatedEnergyKwh, Status, VehicleModel, VehiclePlate, CreatedAt)
                    VALUES 
                    (@Id, @UserId, @StationId, @SlotId, @StationName, @SlotLabel, @ChargerType, @PowerKw, @ScheduledStart, @ScheduledEnd, @DurationMinutes, @EstimatedEnergyKwh, @Status, @VehicleModel, @VehiclePlate, @CreatedAt);
                ";

                using (var cmd = new SqlCommand(insertSql, conn, transaction))
                {
                    cmd.Parameters.Add("@Id", SqlDbType.NVarChar, 50).Value = booking.Id;
                    cmd.Parameters.Add("@UserId", SqlDbType.NVarChar, 50).Value = booking.UserId;
                    cmd.Parameters.Add("@StationId", SqlDbType.NVarChar, 50).Value = booking.StationId;
                    cmd.Parameters.Add("@SlotId", SqlDbType.NVarChar, 50).Value = booking.SlotId;
                    cmd.Parameters.Add("@StationName", SqlDbType.NVarChar, 100).Value = booking.StationName;
                    cmd.Parameters.Add("@SlotLabel", SqlDbType.NVarChar, 50).Value = booking.SlotLabel;
                    cmd.Parameters.Add("@ChargerType", SqlDbType.NVarChar, 50).Value = booking.ChargerType;
                    cmd.Parameters.Add("@PowerKw", SqlDbType.Float).Value = booking.PowerKw;

                    // cmd.Parameters.Add("@ScheduledStart", SqlDbType.DateTime2).Value = booking.ScheduledStart;
                    cmd.Parameters.Add("@ScheduledStart", SqlDbType.DateTime2).Value = startUtc;

                    // cmd.Parameters.Add("@ScheduledEnd", SqlDbType.DateTime2).Value = booking.ScheduledEnd;
                    cmd.Parameters.Add("@ScheduledEnd", SqlDbType.DateTime2).Value = endUtc;

                    cmd.Parameters.Add("@DurationMinutes", SqlDbType.Int).Value = booking.DurationMinutes;
                    cmd.Parameters.Add("@EstimatedEnergyKwh", SqlDbType.Float).Value = booking.EstimatedEnergyKwh;
                    cmd.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = "Confirmed";
                    cmd.Parameters.Add("@VehicleModel", SqlDbType.NVarChar, 100).Value = (object?)booking.VehicleModel ?? DBNull.Value;
                    cmd.Parameters.Add("@VehiclePlate", SqlDbType.NVarChar, 50).Value = (object?)booking.VehiclePlate ?? DBNull.Value;

                    // cmd.Parameters.Add("@CreatedAt", SqlDbType.DateTime2).Value = booking.CreatedAt != default ? booking.CreatedAt : DateTime.UtcNow;
                    cmd.Parameters.Add("@CreatedAt", SqlDbType.DateTime2).Value = createdUtc;

                    cmd.ExecuteNonQuery();
                }

                // 2. Mark slot Occupied
                string updateSlotSql = "UPDATE ChargingSlots SET Status = 'Occupied', ActiveBookingId = @BookingId WHERE Id = @SlotId;";
                using (var cmd = new SqlCommand(updateSlotSql, conn, transaction))
                {
                    cmd.Parameters.Add("@BookingId", SqlDbType.NVarChar, 50).Value = booking.Id;
                    cmd.Parameters.Add("@SlotId", SqlDbType.NVarChar, 50).Value = booking.SlotId;
                    cmd.ExecuteNonQuery();
                }

                // 3. Update Station CurrentLoadKw
                string updateStationSql = "UPDATE Stations SET CurrentLoadKw = CurrentLoadKw + @Power WHERE Id = @StationId;";
                using (var cmd = new SqlCommand(updateStationSql, conn, transaction))
                {
                    cmd.Parameters.Add("@Power", SqlDbType.Float).Value = booking.PowerKw;
                    cmd.Parameters.Add("@StationId", SqlDbType.NVarChar, 50).Value = booking.StationId;
                    cmd.ExecuteNonQuery();
                }

                // 4. Update Transformer CurrentLoadKw
                string updateTransformerSql = @"
                    UPDATE Transformers SET 
                        CurrentLoadKw = CurrentLoadKw + @Power,
                        Status = CASE 
                            WHEN (CurrentLoadKw + @Power) >= (CapacityKw * 0.85) THEN 'Overloaded'
                            WHEN (CurrentLoadKw + @Power) >= (CapacityKw * 0.75) THEN 'Warning'
                            ELSE 'Healthy'
                        END
                    WHERE Id = (SELECT TransformerId FROM Stations WHERE Id = @StationId);
                ";
                using (var cmd = new SqlCommand(updateTransformerSql, conn, transaction))
                {
                    cmd.Parameters.Add("@Power", SqlDbType.Float).Value = booking.PowerKw;
                    cmd.Parameters.Add("@StationId", SqlDbType.NVarChar, 50).Value = booking.StationId;
                    cmd.ExecuteNonQuery();
                }

                transaction.Commit();
                return booking;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public bool CancelBooking(string id)
        {
            var b = GetById(id);
            if (b == null || b.Status == "Cancelled") return false;

            using var conn = new SqlConnection(_connectionString);
            conn.Open();
            using var transaction = conn.BeginTransaction();

            try
            {
                // Update booking status
                using (var cmd = new SqlCommand("UPDATE Bookings SET Status = 'Cancelled' WHERE Id = @Id;", conn, transaction))
                {
                    cmd.Parameters.Add("@Id", SqlDbType.NVarChar, 50).Value = id;
                    cmd.ExecuteNonQuery();
                }

                // Release Slot
                using (var cmd = new SqlCommand("UPDATE ChargingSlots SET Status = 'Available', ActiveBookingId = NULL WHERE Id = @SlotId;", conn, transaction))
                {
                    cmd.Parameters.Add("@SlotId", SqlDbType.NVarChar, 50).Value = b.SlotId;
                    cmd.ExecuteNonQuery();
                }

                // Decrement Station load
                using (var cmd = new SqlCommand("UPDATE Stations SET CurrentLoadKw = CASE WHEN (CurrentLoadKw - @Power) < 0 THEN 0 ELSE (CurrentLoadKw - @Power) END WHERE Id = @StationId;", conn, transaction))
                {
                    cmd.Parameters.Add("@Power", SqlDbType.Float).Value = b.PowerKw;
                    cmd.Parameters.Add("@StationId", SqlDbType.NVarChar, 50).Value = b.StationId;
                    cmd.ExecuteNonQuery();
                }

                // Decrement Transformer load
                string updateTransformerSql = @"
                    UPDATE Transformers SET 
                        CurrentLoadKw = CASE WHEN (CurrentLoadKw - @Power) < 0 THEN 0 ELSE (CurrentLoadKw - @Power) END,
                        Status = CASE 
                            WHEN (CurrentLoadKw - @Power) >= (CapacityKw * 0.85) THEN 'Overloaded'
                            WHEN (CurrentLoadKw - @Power) >= (CapacityKw * 0.75) THEN 'Warning'
                            ELSE 'Healthy'
                        END
                    WHERE Id = (SELECT TransformerId FROM Stations WHERE Id = @StationId);
                ";
                using (var cmd = new SqlCommand(updateTransformerSql, conn, transaction))
                {
                    cmd.Parameters.Add("@Power", SqlDbType.Float).Value = b.PowerKw;
                    cmd.Parameters.Add("@StationId", SqlDbType.NVarChar, 50).Value = b.StationId;
                    cmd.ExecuteNonQuery();
                }

                transaction.Commit();
                return true;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public bool CompleteBooking(string id)
        {
            var b = GetById(id);
            if (b == null || b.Status == "Completed") return false;

            using var conn = new SqlConnection(_connectionString);
            conn.Open();
            using var transaction = conn.BeginTransaction();

            try
            {
                using (var cmd = new SqlCommand("UPDATE Bookings SET Status = 'Completed' WHERE Id = @Id;", conn, transaction))
                {
                    cmd.Parameters.Add("@Id", SqlDbType.NVarChar, 50).Value = id;
                    cmd.ExecuteNonQuery();
                }

                using (var cmd = new SqlCommand("UPDATE ChargingSlots SET Status = 'Available', ActiveBookingId = NULL WHERE Id = @SlotId;", conn, transaction))
                {
                    cmd.Parameters.Add("@SlotId", SqlDbType.NVarChar, 50).Value = b.SlotId;
                    cmd.ExecuteNonQuery();
                }

                using (var cmd = new SqlCommand("UPDATE Stations SET CurrentLoadKw = CASE WHEN (CurrentLoadKw - @Power) < 0 THEN 0 ELSE (CurrentLoadKw - @Power) END WHERE Id = @StationId;", conn, transaction))
                {
                    cmd.Parameters.Add("@Power", SqlDbType.Float).Value = b.PowerKw;
                    cmd.Parameters.Add("@StationId", SqlDbType.NVarChar, 50).Value = b.StationId;
                    cmd.ExecuteNonQuery();
                }

                string updateTransformerSql = @"
                    UPDATE Transformers SET 
                        CurrentLoadKw = CASE WHEN (CurrentLoadKw - @Power) < 0 THEN 0 ELSE (CurrentLoadKw - @Power) END,
                        Status = CASE 
                            WHEN (CurrentLoadKw - @Power) >= (CapacityKw * 0.85) THEN 'Overloaded'
                            WHEN (CurrentLoadKw - @Power) >= (CapacityKw * 0.75) THEN 'Warning'
                            ELSE 'Healthy'
                        END
                    WHERE Id = (SELECT TransformerId FROM Stations WHERE Id = @StationId);
                ";
                using (var cmd = new SqlCommand(updateTransformerSql, conn, transaction))
                {
                    cmd.Parameters.Add("@Power", SqlDbType.Float).Value = b.PowerKw;
                    cmd.Parameters.Add("@StationId", SqlDbType.NVarChar, 50).Value = b.StationId;
                    cmd.ExecuteNonQuery();
                }

                transaction.Commit();
                return true;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public void PurgeHistoricBookings()
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("DELETE FROM Bookings WHERE Status IN ('Completed', 'Cancelled');", conn);
            conn.Open();
            cmd.ExecuteNonQuery();
        }

        private static Booking MapBooking(SqlDataReader r)
        {
            return new Booking
            {
                Id = r["Id"].ToString() ?? string.Empty,
                UserId = r["UserId"].ToString() ?? string.Empty,
                StationId = r["StationId"].ToString() ?? string.Empty,
                SlotId = r["SlotId"].ToString() ?? string.Empty,
                StationName = r["StationName"].ToString() ?? string.Empty,
                SlotLabel = r["SlotLabel"].ToString() ?? string.Empty,
                ChargerType = r["ChargerType"].ToString() ?? "Normal",
                PowerKw = Convert.ToDouble(r["PowerKw"]),
                
                // ScheduledStart = Convert.ToDateTime(r["ScheduledStart"]),
                ScheduledStart = DateTime.SpecifyKind(Convert.ToDateTime(r["ScheduledStart"]), DateTimeKind.Utc),

                // ScheduledEnd = Convert.ToDateTime(r["ScheduledEnd"]),
                ScheduledEnd = DateTime.SpecifyKind(Convert.ToDateTime(r["ScheduledEnd"]), DateTimeKind.Utc),

                DurationMinutes = Convert.ToInt32(r["DurationMinutes"]),
                EstimatedEnergyKwh = Convert.ToDouble(r["EstimatedEnergyKwh"]),
                Status = r["Status"].ToString() ?? "Pending",
                VehicleModel = r["VehicleModel"] != DBNull.Value ? r["VehicleModel"].ToString() ?? string.Empty : string.Empty,
                VehiclePlate = r["VehiclePlate"] != DBNull.Value ? r["VehiclePlate"].ToString() ?? string.Empty : string.Empty,

                // CreatedAt = Convert.ToDateTime(r["CreatedAt"])
                CreatedAt = DateTime.SpecifyKind(Convert.ToDateTime(r["CreatedAt"]), DateTimeKind.Utc)
            };
        }
    }
}

