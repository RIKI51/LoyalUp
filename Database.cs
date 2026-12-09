
using Microsoft.Data.Sqlite;
using System;
using System.IO;

namespace LoyalUp
{
    public class Database
    {
        static Database()
        {
            SQLitePCL.Batteries_V2.Init();
        }

        private static readonly string dbPath =
            Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "LoyaltyDB.db"
            );

        private static readonly string connectionString =
            $"Data Source={dbPath}";

        public static SqliteConnection GetConnection()
        {
            if (!File.Exists(dbPath))
            {
                throw new FileNotFoundException(
                    "База данных не найдена: " + dbPath
                );
            }

            return new SqliteConnection(connectionString);
        }
    }
}
