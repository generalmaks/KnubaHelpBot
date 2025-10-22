using KnubaHelpBot.Models;
using Microsoft.Data.Sqlite;

namespace KnubaHelpBot.Database;

public static class Database
{
    private static readonly string ConnectionString = @"Data Source=database.db;";

    public static SqliteConnection GetConnection() => new(ConnectionString);

    public static readonly List<HelpForm> Forms = [];
}