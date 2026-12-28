using System.IO;
using System.Windows;
using Microsoft.Extensions.Configuration;
using MocCafe.Repositories;
using MocCafe.Services;
using MySqlConnector;

namespace MocCafe.Helpers;

public static class DbConnection
{
    private static (ICatalogRepository, InventoryService, PaymentService) CreateStore(
        ICatalogRepository catalog, ISalesRepository? sales = null)
    {
        var inventory = new InventoryService(catalog.GetIngredients());
        return (catalog, inventory, new PaymentService(inventory, sales));
    }

    public static (ICatalogRepository Catalog, InventoryService Inventory, PaymentService Payments) OpenStore()
    {
        try
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json")
                .AddJsonFile("appsettings.Local.json", optional: true)
                .Build();

            if (!bool.TryParse(config["UseMySqlCatalog"], out bool enabled))
                throw new InvalidDataException("UseMySqlCatalog phải là true hoặc false.");

            if (!enabled)
                return CreateStore(new SampleCatalogRepository());

            var settings = new MySqlConnectionStringBuilder(config.GetConnectionString("MocCafe")
                ?? throw new InvalidDataException("Thiếu ConnectionStrings.MocCafe."));
            if (!string.IsNullOrEmpty(config["MySqlPassword"]))
                settings.Password = config["MySqlPassword"];

            return CreateStore(new MySqlCatalogRepository(settings.ConnectionString),
                new MySqlSalesRepository(settings.ConnectionString));
        }
        catch (Exception ex) when (ex is IOException or FormatException or ArgumentException
            or InvalidDataException or UnauthorizedAccessException or MySqlException or InvalidOperationException)
        {
            string reason = ex is MySqlException sql
                ? $"MySQL báo lỗi {sql.Number}. Kiểm tra máy chủ, tài khoản và database moccafe."
                : "Kiểm tra appsettings.json và appsettings.Local.json.";

            MessageBox.Show(reason + "\nỨng dụng sẽ dùng dữ liệu mẫu trong phiên này.",
                "Không tải được cấu hình hoặc danh mục", MessageBoxButton.OK, MessageBoxImage.Warning);
            return CreateStore(new SampleCatalogRepository());
        }
    }
}
