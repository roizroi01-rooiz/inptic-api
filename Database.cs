using System;
using System.Collections.Generic;
using Npgsql;
using GestionApp;

namespace GestionApp.Data
{
    public static class Database
    {
        // Votre chaîne de connexion Supabase
        private static readonly string ConnectionString = Environment.GetEnvironmentVariable("DATABASE_URL") 
            ?? "postgresql://postgres:54321Rooiz54321Rooi@db.umsmvrtotmushsrxgkjg.supabase.co:5432/postgres";

        public static void Initialize()
        {
            if (string.IsNullOrEmpty(ConnectionString)) return;
            using (var connection = new NpgsqlConnection(ConnectionString))
            {
                connection.Open();
                var command = connection.CreateCommand();
                command.CommandText = @"
                    CREATE TABLE IF NOT EXISTS Users (
                        Id SERIAL PRIMARY KEY,
                        Nom VARCHAR(255) NOT NULL,
                        Email VARCHAR(255) NOT NULL UNIQUE,
                        MotDePasse VARCHAR(255) NOT NULL
                    );";
                command.ExecuteNonQuery();
            }
        }

        public static List<User> GetUsers()
        {
            var users = new List<User>();
            if (string.IsNullOrEmpty(ConnectionString)) return users;
            using (var connection = new NpgsqlConnection(ConnectionString))
            {
                connection.Open();
                var command = connection.CreateCommand();
                command.CommandText = "SELECT Nom, Email, MotDePasse FROM Users";
                using (var reader = command.ExecuteReader())
                    while (reader.Read())
                        users.Add(new User { Nom = reader.GetString(0), Email = reader.GetString(1), MotDePasse = reader.GetString(2) });
            }
            return users;
        }

        public static bool EmailExists(string email)
        {
            if (string.IsNullOrEmpty(ConnectionString)) return false;
            using (var connection = new NpgsqlConnection(ConnectionString))
            {
                connection.Open();
                var command = connection.CreateCommand();
                command.CommandText = "SELECT COUNT(*) FROM Users WHERE Email = @Email";
                command.Parameters.AddWithValue("@Email", email.ToLower().Trim());
                return (long)command.ExecuteScalar() > 0;
            }
        }

        public static void CreateUser(string nom, string email, string motDePasse)
        {
            using (var connection = new NpgsqlConnection(ConnectionString))
            {
                connection.Open();
                var command = connection.CreateCommand();
                command.CommandText = "INSERT INTO Users (Nom, Email, MotDePasse) VALUES (@Nom, @Email, @MotDePasse)";
                command.Parameters.AddWithValue("@Nom", nom.Trim());
                command.Parameters.AddWithValue("@Email", email.ToLower().Trim());
                command.Parameters.AddWithValue("@MotDePasse", motDePasse);
                command.ExecuteNonQuery();
            }
        }

        public static User Authenticate(string email, string motDePasse)
        {
            if (string.IsNullOrEmpty(ConnectionString)) return null;
            using (var connection = new NpgsqlConnection(ConnectionString))
            {
                connection.Open();
                var command = connection.CreateCommand();
                command.CommandText = "SELECT Nom, Email, MotDePasse FROM Users WHERE Email = @Email AND MotDePasse = @MotDePasse";
                command.Parameters.AddWithValue("@Email", email.ToLower().Trim());
                command.Parameters.AddWithValue("@MotDePasse", motDePasse);
                using (var reader = command.ExecuteReader())
                    if (reader.Read()) return new User { Nom = reader.GetString(0), Email = reader.GetString(1), MotDePasse = reader.GetString(2) };
            }
            return null;
        }
    }
}