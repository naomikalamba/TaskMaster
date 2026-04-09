using System;
using System.IO;
using System.Data.SQLite;
using System.Security.Cryptography;

namespace TaskMaster
{
    public static class Database
    {
        private static readonly string dbName = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "taskmaster.db");
        public static readonly string ConnectionString = $"Data Source={dbName};Version=3;";

        public static void Initialize()
        {
            if (!File.Exists(dbName))
                SQLiteConnection.CreateFile(dbName);

            CreateTables();

            EnsureOwnerColumnExists();
            EnsureUserFullNameColumnExists();

            if (!AnyUserExists())
                CreateUser("admin", "admin123", "Administrator");
        }

        private static void CreateTables()
        {
            using (var conn = new SQLiteConnection(ConnectionString))
            {
                conn.Open();

                string createTasksTable = @"
            CREATE TABLE IF NOT EXISTS Tasks (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Title TEXT NOT NULL,
                Description TEXT,
                Category TEXT,
                DueDate TEXT,
                Status TEXT,
                OwnerUsername TEXT
            );";
                using (var cmd = new SQLiteCommand(createTasksTable, conn))
                    cmd.ExecuteNonQuery();

                string createUsersTable = @"
            CREATE TABLE IF NOT EXISTS Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Username TEXT NOT NULL UNIQUE,
                FullName TEXT,
                PasswordHash BLOB NOT NULL,
                Salt BLOB NOT NULL,
                CreatedAt TEXT NOT NULL
            );";
                using (var cmd = new SQLiteCommand(createUsersTable, conn))
                    cmd.ExecuteNonQuery();

           
                string createCategoriesTable = @"
            CREATE TABLE IF NOT EXISTS Categories (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL UNIQUE
            );";
                using (var cmd = new SQLiteCommand(createCategoriesTable, conn))
                    cmd.ExecuteNonQuery();

                // ✅ THEN SEED
                SeedCategories(conn);

                using (var cmd = new SQLiteCommand(
                    "CREATE INDEX IF NOT EXISTS idx_tasks_owner ON Tasks(OwnerUsername);", conn))
                    cmd.ExecuteNonQuery();
            }
        }


        private static void EnsureOwnerColumnExists()
        {
            try
            {
                using (var conn = new SQLiteConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new SQLiteCommand("PRAGMA table_info(Tasks);", conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        bool found = false;
                        while (reader.Read())
                        {
                            if (string.Equals(reader["name"].ToString(), "OwnerUsername", StringComparison.OrdinalIgnoreCase))
                            { found = true; break; }
                        }
                        if (!found)
                        {
                            using (var add = new SQLiteCommand("ALTER TABLE Tasks ADD COLUMN OwnerUsername TEXT;", conn))
                                add.ExecuteNonQuery();
                        }
                    }
                }
            }
            catch { /* ignore upgrade errors */ }
        }

        private static void EnsureUserFullNameColumnExists()
        {
            try
            {
                using (var conn = new SQLiteConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new SQLiteCommand("PRAGMA table_info(Users);", conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        bool found = false;
                        while (reader.Read())
                        {
                            if (string.Equals(reader["name"].ToString(), "FullName", StringComparison.OrdinalIgnoreCase))
                            { found = true; break; }
                        }
                        if (!found)
                        {
                            using (var add = new SQLiteCommand("ALTER TABLE Users ADD COLUMN FullName TEXT;", conn))
                                add.ExecuteNonQuery();
                        }
                    }
                }
            }
            catch { /* ignore upgrade errors */ }
        }

        public static bool AnyUserExists()
        {
            using (var conn = new SQLiteConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = new SQLiteCommand("SELECT COUNT(1) FROM Users;", conn))
                    return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        // 2-arg kept for compatibility
        public static bool CreateUser(string username, string password)
            => CreateUser(username, password, null);

        // 3-arg (username, password, fullName)
        public static bool CreateUser(string username, string password, string fullName)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
                return false;

            if (UserExists(username)) return false;

            byte[] salt = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);

            byte[] hash = HashPassword(password, salt);

            using (var conn = new SQLiteConnection(ConnectionString))
            {
                conn.Open();
                string q = "INSERT INTO Users (Username, FullName, PasswordHash, Salt, CreatedAt) VALUES (@u, @f, @h, @s, @c)";
                using (var cmd = new SQLiteCommand(q, conn))
                {
                    cmd.Parameters.AddWithValue("@u", username);
                    cmd.Parameters.AddWithValue("@f", string.IsNullOrWhiteSpace(fullName) ? (object)DBNull.Value : fullName);
                    cmd.Parameters.AddWithValue("@h", hash);
                    cmd.Parameters.AddWithValue("@s", salt);
                    cmd.Parameters.AddWithValue("@c", DateTime.UtcNow.ToString("o"));
                    cmd.ExecuteNonQuery();
                    return true;
                }
            }
        }

        public static bool UserExists(string username)
        {
            using (var conn = new SQLiteConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = new SQLiteCommand("SELECT COUNT(1) FROM Users WHERE Username = @u;", conn))
                {
                    cmd.Parameters.AddWithValue("@u", username);
                    return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                }
            }
        }

        public static bool VerifyUser(string username, string password)
        {
            using (var conn = new SQLiteConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = new SQLiteCommand("SELECT PasswordHash, Salt FROM Users WHERE Username = @u;", conn))
                {
                    cmd.Parameters.AddWithValue("@u", username);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (!reader.Read()) return false;
                        var storedHash = (byte[])reader["PasswordHash"];
                        var salt = (byte[])reader["Salt"];
                        var computed = HashPassword(password, salt);
                        return AreEqualSlow(storedHash, computed);
                    }
                }
            }
        }

        private static byte[] HashPassword(string password, byte[] salt)
        {
            using (var derive = new Rfc2898DeriveBytes(password, salt, 100000, HashAlgorithmName.SHA256))
                return derive.GetBytes(32);
        }

        private static bool AreEqualSlow(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }

        // helper: retrieve full name (may return null)
        public static string GetUserFullName(string username)
        {
            using (var conn = new SQLiteConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = new SQLiteCommand("SELECT FullName FROM Users WHERE Username = @u LIMIT 1;", conn))
                {
                    cmd.Parameters.AddWithValue("@u", username);
                    var v = cmd.ExecuteScalar();
                    return v?.ToString();
                }
            }
        }
        private static void SeedCategories(SQLiteConnection conn)
        {
            string seed = @"
        INSERT OR IGNORE INTO Categories (Name)
        VALUES ('Work'), ('Study'), ('Personal');
    ";
            using (var cmd = new SQLiteCommand(seed, conn))
                cmd.ExecuteNonQuery();
        }

    }
}

