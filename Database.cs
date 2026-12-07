
using Microsoft.Data.Sqlite;
using System;
using System.IO;

namespace LoyalUp
{
    public class Database
    {
        private static string dbPath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "LoyaltyDB (1).db");

        private static string connectionString =
            $"Data Source={dbPath}";

        public static SqliteConnection GetConnection()
        {
            return new SqliteConnection(connectionString);
        }
    }
}

