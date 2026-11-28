using System.Data;
using EVChargingGrid.Models;
using Microsoft.Data.SqlClient;

namespace EVChargingGrid.Data
{
    public interface ITransformerRepository
    {
        List<Transformer> GetAll();
        Transformer? GetById(string id);
        void Update(Transformer transformer);
        void UpdateLoad(string id, double currentLoadKw);
        void ResetLoads(double targetPercent = 40.0);
    }

    public class TransformerRepository : ITransformerRepository
    {
        private readonly string _connectionString;

        public TransformerRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("DefaultConnection not found in configuration.");
        }

        public List<Transformer> GetAll()
        {
            var list = new List<Transformer>();
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT * FROM Transformers ORDER BY Name ASC;", conn);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(MapTransformer(reader));
            }
            return list;
        }

        public Transformer? GetById(string id)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT * FROM Transformers WHERE Id = @Id;", conn);
            cmd.Parameters.Add("@Id", SqlDbType.NVarChar, 50).Value = id;

            conn.Open();
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return MapTransformer(reader);
            }
            return null;
        }

        public void Update(Transformer transformer)
        {
            using var conn = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE Transformers SET
                    Name = @Name,
                    CapacityKw = @CapacityKw,
                    CurrentLoadKw = @CurrentLoadKw,
                    Status = @Status,
                    Location = @Location,
                    WarningThresholdPercent = @WarningThresholdPercent
                WHERE Id = @Id;
            ";

            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@Id", SqlDbType.NVarChar, 50).Value = transformer.Id;
            cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = transformer.Name;
            cmd.Parameters.Add("@CapacityKw", SqlDbType.Float).Value = transformer.CapacityKw;
            cmd.Parameters.Add("@CurrentLoadKw", SqlDbType.Float).Value = transformer.CurrentLoadKw;
            cmd.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = transformer.Status;
            cmd.Parameters.Add("@Location", SqlDbType.NVarChar, 200).Value = transformer.Location;
            cmd.Parameters.Add("@WarningThresholdPercent", SqlDbType.Int).Value = transformer.WarningThresholdPercent;

            conn.Open();
            cmd.ExecuteNonQuery();
        }

        public void UpdateLoad(string id, double currentLoadKw)
        {
            var t = GetById(id);
            if (t == null) return;

            double pct = t.CapacityKw > 0 ? (currentLoadKw / t.CapacityKw) * 100 : 0;
            string status = pct >= 85 ? "Overloaded" : (pct >= t.WarningThresholdPercent ? "Warning" : "Healthy");

            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("UPDATE Transformers SET CurrentLoadKw = @Load, Status = @Status WHERE Id = @Id;", conn);
            cmd.Parameters.Add("@Load", SqlDbType.Float).Value = currentLoadKw;
            cmd.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = status;
            cmd.Parameters.Add("@Id", SqlDbType.NVarChar, 50).Value = id;

            conn.Open();
            cmd.ExecuteNonQuery();
        }

        public void ResetLoads(double targetPercent = 40.0)
        {
            using var conn = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE Transformers SET 
                    CurrentLoadKw = ROUND(CapacityKw * (@Pct / 100.0), 1),
                    Status = 'Healthy';
            ";
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@Pct", SqlDbType.Float).Value = targetPercent;

            conn.Open();
            cmd.ExecuteNonQuery();
        }

        private static Transformer MapTransformer(SqlDataReader r)
        {
            return new Transformer
            {
                Id = r["Id"].ToString() ?? string.Empty,
                Name = r["Name"].ToString() ?? string.Empty,
                CapacityKw = Convert.ToDouble(r["CapacityKw"]),
                CurrentLoadKw = Convert.ToDouble(r["CurrentLoadKw"]),
                Status = r["Status"].ToString() ?? "Healthy",
                Location = r["Location"].ToString() ?? string.Empty,
                WarningThresholdPercent = Convert.ToInt32(r["WarningThresholdPercent"]),
                CreatedAt = Convert.ToDateTime(r["CreatedAt"])
            };
        }
    }
}

