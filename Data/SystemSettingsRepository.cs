using System.Data;
using Microsoft.Data.SqlClient;

namespace EVChargingGrid.Data
{
    public interface ISystemSettingsRepository
    {
        Dictionary<string, string> GetAllSettings();
        string GetSetting(string key, string defaultValue = "");
        void SaveSetting(string key, string value);
    }

    public class SystemSettingsRepository : ISystemSettingsRepository
    {
        private readonly string _connectionString;

        public SystemSettingsRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("DefaultConnection not found in configuration.");
        }

        public Dictionary<string, string> GetAllSettings()
        {
            var dict = new Dictionary<string, string>();
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT KeyName, KeyValue FROM SystemSettings;", conn);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                dict[reader["KeyName"].ToString() ?? string.Empty] = reader["KeyValue"].ToString() ?? string.Empty;
            }
            return dict;
        }

        public string GetSetting(string key, string defaultValue = "")
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT KeyValue FROM SystemSettings WHERE KeyName = @Key;", conn);
            cmd.Parameters.Add("@Key", SqlDbType.NVarChar, 50).Value = key;

            conn.Open();
            var res = cmd.ExecuteScalar();
            return res != null ? res.ToString() ?? defaultValue : defaultValue;
        }

        public void SaveSetting(string key, string value)
        {
            using var conn = new SqlConnection(_connectionString);
            string sql = @"
                IF EXISTS (SELECT 1 FROM SystemSettings WHERE KeyName = @Key)
                    UPDATE SystemSettings SET KeyValue = @Value WHERE KeyName = @Key;
                ELSE
                    INSERT INTO SystemSettings (KeyName, KeyValue) VALUES (@Key, @Value);
            ";

            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@Key", SqlDbType.NVarChar, 50).Value = key;
            cmd.Parameters.Add("@Value", SqlDbType.NVarChar, 200).Value = value;

            conn.Open();
            cmd.ExecuteNonQuery();
        }
    }
}

