using Slang.IDE.Cache.Internals;
using Slang.IDE.Domain.Entities.IDE;
using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;

namespace Slang.IDE.Cache.Queries
{
    public static class BookmarkQueriesCollection
    {
        private static readonly SqliteConnection _connection = new SqliteConnection(Consts.ConnectionString);

        public static void CreateTable()
        {
            CheckConnection();

            using var command = new SqliteCommand(@"CREATE TABLE IF NOT EXISTS Bookmarks (Id TEXT
, Name TEXT
, FilePath TEXT
, Line INTEGER
, Created INTEGER
, PRIMARY KEY(Id, FilePath, Line));", _connection);
            command.ExecuteNonQuery();
        }

        public static bool Insert(string id, string name, string filePath, int line)
        {
            CheckConnection();
            using var command = new SqliteCommand("INSERT INTO Bookmarks (Id, Name, FilePath, Line, Created) VALUES (@Id, @Name, @FilePath, @Line, strftime('%s','now'))", _connection);
            command.Parameters.AddWithValue("@Id", id);
            command.Parameters.AddWithValue("@Name", name);
            command.Parameters.AddWithValue("@FilePath", filePath);
            command.Parameters.AddWithValue("@Line", line);

            return command.ExecuteNonQuery() > 0;
        }

        public static bool Delete(string id, string filePath, int line)
        {
            CheckConnection();
            using var command = new SqliteCommand("DELETE FROM Bookmarks WHERE FilePath = @FilePath AND Line = @Line AND Id = @Id", _connection);
            command.Parameters.AddWithValue("@Id", id);
            command.Parameters.AddWithValue("@FilePath", filePath);
            command.Parameters.AddWithValue("@Line", line);

            return command.ExecuteNonQuery() > 0;
        }

        public static IEnumerable<Bookmark> FetchAll()
        {
            CheckConnection();
            using var command = new SqliteCommand("SELECT * FROM Bookmarks ORDER BY Created ASC", _connection);

            using var reader = command.ExecuteReader();

            var list = new List<Bookmark>();
            while (reader.Read())
            {
                list.Add(new Bookmark
                {
                    Name = reader.GetString(reader.GetOrdinal("Name")),
                    FilePath = reader.GetString(reader.GetOrdinal("FilePath")),
                    Line = reader.GetInt32(reader.GetOrdinal("Line")),
                    Id = reader.GetString(reader.GetOrdinal("Id"))
                });
            }

            return list;
        }

        private static void CheckConnection()
        {
            if (_connection.State != System.Data.ConnectionState.Open)
            {
                _connection.Open();
            }
        }
    }
}
