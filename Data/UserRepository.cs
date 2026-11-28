using System.Data;
using System.Security.Cryptography;
using EVChargingGrid.Models;
using Microsoft.Data.SqlClient;

namespace EVChargingGrid.Data
{
    public interface IUserRepository
    {
        List<AppUser> GetAll();
        AppUser? GetById(string id);
        AppUser? GetByEmail(string email);
        bool Register(AppUser user);
        void Update(AppUser user);
        AppUser? Authenticate(string email, string password);
    }

    public class UserRepository : IUserRepository
    {
        private readonly string _connectionString;

        public UserRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("DefaultConnection not found in configuration.");
        }

        public List<AppUser> GetAll()
        {
            var list = new List<AppUser>();
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT * FROM Users ORDER BY FullName ASC;", conn);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(MapUser(reader));
            }
            return list;
        }

        public AppUser? GetById(string id)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT * FROM Users WHERE Id = @Id;", conn);
            cmd.Parameters.Add("@Id", SqlDbType.NVarChar, 50).Value = id;

            conn.Open();
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return MapUser(reader);
            }
            return null;
        }

        public AppUser? GetByEmail(string email)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT * FROM Users WHERE LOWER(Email) = LOWER(@Email);", conn);
            cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 150).Value = email.Trim();

            conn.Open();
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return MapUser(reader);
            }
            return null;
        }

        public bool Register(AppUser user)
        {
            if (GetByEmail(user.Email) != null)
            {
                return false; // Email already registered
            }

            if (string.IsNullOrWhiteSpace(user.Id))
            {
                user.Id = "user-" + Guid.NewGuid().ToString("N")[..8];
            }

            using var conn = new SqlConnection(_connectionString);
            string sql = @"
                INSERT INTO Users 
                (Id, FullName, Email, Password, Phone, Role, VehicleModel, VehiclePlate, BatteryCapacity, RegisteredAt, IsActive)
                VALUES 
                (@Id, @FullName, @Email, @Password, @Phone, @Role, @VehicleModel, @VehiclePlate, @BatteryCapacity, @RegisteredAt, @IsActive);
            ";

            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@Id", SqlDbType.NVarChar, 50).Value = user.Id;
            cmd.Parameters.Add("@FullName", SqlDbType.NVarChar, 100).Value = user.FullName;
            cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 150).Value = user.Email.Trim();
            cmd.Parameters.Add("@Password", SqlDbType.NVarChar, 200).Value = HashPassword(user.Password);
            cmd.Parameters.Add("@Phone", SqlDbType.NVarChar, 50).Value = (object?)user.Phone ?? DBNull.Value;
            cmd.Parameters.Add("@Role", SqlDbType.NVarChar, 50).Value = string.IsNullOrWhiteSpace(user.Role) ? "User" : user.Role;
            cmd.Parameters.Add("@VehicleModel", SqlDbType.NVarChar, 100).Value = (object?)user.VehicleModel ?? DBNull.Value;
            cmd.Parameters.Add("@VehiclePlate", SqlDbType.NVarChar, 50).Value = (object?)user.VehiclePlate ?? DBNull.Value;
            cmd.Parameters.Add("@BatteryCapacity", SqlDbType.Float).Value = user.BatteryCapacity > 0 ? user.BatteryCapacity : 40.0;
            cmd.Parameters.Add("@RegisteredAt", SqlDbType.DateTime2).Value = user.RegisteredAt;
            cmd.Parameters.Add("@IsActive", SqlDbType.Bit).Value = user.IsActive;

            conn.Open();
            cmd.ExecuteNonQuery();
            return true;
        }

        public void Update(AppUser user)
        {
            using var conn = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE Users SET
                    FullName = @FullName,
                    Phone = @Phone,
                    VehicleModel = @VehicleModel,
                    VehiclePlate = @VehiclePlate,
                    BatteryCapacity = @BatteryCapacity
                WHERE Id = @Id;
            ";

            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@Id", SqlDbType.NVarChar, 50).Value = user.Id;
            cmd.Parameters.Add("@FullName", SqlDbType.NVarChar, 100).Value = user.FullName;
            cmd.Parameters.Add("@Phone", SqlDbType.NVarChar, 50).Value = (object?)user.Phone ?? DBNull.Value;
            cmd.Parameters.Add("@VehicleModel", SqlDbType.NVarChar, 100).Value = (object?)user.VehicleModel ?? DBNull.Value;
            cmd.Parameters.Add("@VehiclePlate", SqlDbType.NVarChar, 50).Value = (object?)user.VehiclePlate ?? DBNull.Value;
            cmd.Parameters.Add("@BatteryCapacity", SqlDbType.Float).Value = user.BatteryCapacity;

            conn.Open();
            cmd.ExecuteNonQuery();
        }

        public AppUser? Authenticate(string email, string password)
        {
            var user = GetByEmail(email);
            if (user == null || !user.IsActive) return null;

            if (VerifyPassword(password, user.Password))
            {
                // Transparently upgrade legacy plaintext passwords to PBKDF2 hash
                if (!user.Password.StartsWith("pbkdf2$", StringComparison.Ordinal))
                {
                    UpgradePasswordHash(user.Id, HashPassword(password));
                }
                return user;
            }
            return null;
        }

        private void UpgradePasswordHash(string userId, string hashedPassword)
        {
            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("UPDATE Users SET Password = @Password WHERE Id = @Id;", conn);
            cmd.Parameters.Add("@Password", SqlDbType.NVarChar, 200).Value = hashedPassword;
            cmd.Parameters.Add("@Id", SqlDbType.NVarChar, 50).Value = userId;
            conn.Open();
            cmd.ExecuteNonQuery();
        }

        public static string HashPassword(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(16);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
            return $"pbkdf2${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
        }

        public static bool VerifyPassword(string password, string stored)
        {
            if (string.IsNullOrEmpty(stored)) return false;
            if (!stored.StartsWith("pbkdf2$", StringComparison.Ordinal))
            {
                return stored == password;
            }

            var parts = stored.Split('$');
            if (parts.Length != 3) return false;

            byte[] salt = Convert.FromBase64String(parts[1]);
            byte[] expectedHash = Convert.FromBase64String(parts[2]);
            byte[] actualHash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }

        private static AppUser MapUser(SqlDataReader r)
        {
            return new AppUser
            {
                Id = r["Id"].ToString() ?? string.Empty,
                FullName = r["FullName"].ToString() ?? string.Empty,
                Email = r["Email"].ToString() ?? string.Empty,
                Password = r["Password"].ToString() ?? string.Empty,
                Phone = r["Phone"] != DBNull.Value ? r["Phone"].ToString() ?? string.Empty : string.Empty,
                Role = r["Role"].ToString() ?? "User",
                VehicleModel = r["VehicleModel"] != DBNull.Value ? r["VehicleModel"].ToString() ?? string.Empty : string.Empty,
                VehiclePlate = r["VehiclePlate"] != DBNull.Value ? r["VehiclePlate"].ToString() ?? string.Empty : string.Empty,
                BatteryCapacity = Convert.ToDouble(r["BatteryCapacity"]),
                RegisteredAt = Convert.ToDateTime(r["RegisteredAt"]),
                IsActive = Convert.ToBoolean(r["IsActive"])
            };
        }
    }
}

