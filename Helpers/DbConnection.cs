using System.IO;
using Microsoft.Extensions.Configuration;
using MocCafe.Repositories;
using MySqlConnector;

namespace MocCafe.Helpers;

public static class DbConnection
{
    public static (CafeDatabase Database, string? Bin, string? Account) OpenStore()
    {
        if (Environment.GetCommandLineArgs().Contains("--demo"))
            return (new CafeDatabase(), null, null);

        var config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json")
            .AddJsonFile("appsettings.Local.json", optional: true)
            .Build();

        if (!bool.TryParse(config["UseMySqlCatalog"], out bool enabled))
            throw new InvalidDataException("UseMySqlCatalog phải là true hoặc false.");
        if (!enabled) return (new CafeDatabase(), null, null);

        var settings = new MySqlConnectionStringBuilder(config.GetConnectionString("MocCafe")
            ?? throw new InvalidDataException("Thiếu ConnectionStrings.MocCafe."));
        if (!string.IsNullOrEmpty(config["MySqlPassword"]))
            settings.Password = config["MySqlPassword"];

        return (new CafeDatabase(settings.ConnectionString), config["VietQR:Bin"], config["VietQR:Account"]);
    }
}
