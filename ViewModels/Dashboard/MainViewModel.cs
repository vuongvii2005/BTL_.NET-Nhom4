using System.Collections.ObjectModel;
using MocCafe.Helpers;
using MocCafe.Models;
using MocCafe.Repositories;
using MocCafe.Services;
using MocCafe.ViewModels.Inventory;
using MocCafe.ViewModels.Orders;
using MocCafe.ViewModels.Products;
using MocCafe.ViewModels.Reports;

namespace MocCafe.ViewModels.Dashboard;

public sealed class MainViewModel : ObservableObject
{
    private readonly InventoryService _inventory;
    private readonly PaymentService _payments;

    public MainViewModel() : this(DbConnection.OpenStore()) { }

    private MainViewModel((ICatalogRepository Catalog, InventoryService Inventory, PaymentService Payments) store)
    {
        var catalog = store.Catalog;
        DataSourceLabel = catalog is MySqlCatalogRepository
            ? "MySQL · Đơn hàng và kho"
            : "Dữ liệu mẫu · Chỉ lưu trong phiên";
        var menu = catalog.GetProducts();
        var ingredients = catalog.GetIngredients();
        var units = ingredients.ToDictionary(item => item.Name, item => item.Unit);

        _inventory = store.Inventory;
        _payments = store.Payments;
        foreach (var receipt in _payments.Sales) AddTicket(receipt);
        Cashier = new CashierViewModel(menu, _payments);
        Cashier.Paid += OnPaid;

        Recipes = menu.Select(product => new RecipeViewModel(product, units)).ToList();
        Inventory = ReadInventory();
        Report = new ReportViewModel(_payments.Sales);
    }

    public string DataSourceLabel { get; }
    public DateTime StartedAt { get; } = DateTime.Now;
    public CashierViewModel Cashier { get; }
    public ObservableCollection<ReceiptViewModel> Pending { get; } = new();
    public ObservableCollection<ReceiptViewModel> History { get; } = new();
    public IReadOnlyList<RecipeViewModel> Recipes { get; }
    public IReadOnlyList<IngredientViewModel> Inventory { get; private set; }
    public ReportViewModel Report { get; private set; }

    private IReadOnlyList<IngredientViewModel> ReadInventory()
        => _inventory.Ingredients.Select(item =>
            new IngredientViewModel(item, _inventory.GetStock(item.Name))).ToList();

    private void AddTicket(Receipt receipt)
    {
        // Hàng chờ và lịch sử cùng theo dõi một phiếu.
        var ticket = new ReceiptViewModel(receipt, Advance);
        if (receipt.Status != OrderStatus.Delivered) Pending.Add(ticket);
        History.Insert(0, ticket);
    }

    private void OnPaid(Receipt receipt)
    {
        AddTicket(receipt);
        Inventory = ReadInventory();
        Report = new ReportViewModel(_payments.Sales);
        Notify(nameof(Inventory));
        Notify(nameof(Report));
    }

    private void Advance(ReceiptViewModel ticket)
    {
        try
        {
            _payments.Advance(ticket.Receipt);
        }
        catch (InvalidOperationException ex)
        {
            System.Windows.MessageBox.Show(ex.Message, "Không cập nhật được đơn");
            return;
        }
        ticket.RefreshStatus();
        if (ticket.Receipt.Status == OrderStatus.Delivered)
        {
            Pending.Remove(ticket);
        }
    }
}

