using System.Globalization;
using System.Windows.Input;
using MocCafe.Commands;
using MocCafe.Helpers;
using MocCafe.Models;
using MocCafe.Services;

namespace MocCafe.ViewModels.Orders;

public sealed class CashierViewModel : ObservableObject
{
    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");
    private readonly PaymentService _payments;
    private readonly Order _order = new();
    private Product _product;
    private string _size = "M";
    private string _ice = "Đá thường";
    private int _sugar = 100;
    private bool _pearls;
    private string _quantity = "1";
    private string _cash = "";
    private string _message = "";

    public CashierViewModel(IReadOnlyList<Product> menu, PaymentService payments)
    {
        Menu = menu;
        _product = menu.First();
        _payments = payments;
        AddCommand = new RelayCommand(Add);
        RemoveCommand = new RelayCommand(Remove);
        PayCommand = new RelayCommand(Pay);
        CashCommand = new RelayCommand(value => Cash = value?.ToString() ?? "");
    }

    public event Action<Receipt>? Paid;

    public ICommand AddCommand { get; }
    public ICommand RemoveCommand { get; }
    public ICommand PayCommand { get; }
    public ICommand CashCommand { get; }

    public IReadOnlyList<Product> Menu { get; }
    public IReadOnlyList<string> Sizes { get; } = ["M", "L"];
    public IReadOnlyList<int> SugarLevels { get; } = [0, 50, 100];
    public IReadOnlyList<string> IceLevels { get; } = ["Đá thường", "Ít đá", "Không đá"];
    public IReadOnlyList<OrderLine> Cart => _order.Lines;
    public decimal Total => _order.Total;
    public int Cups => Cart.Sum(line => line.Quantity);

    public Product Product { get => _product; set => Set(ref _product, value); }
    public string Size { get => _size; set => Set(ref _size, value); }
    public string Ice { get => _ice; set => Set(ref _ice, value); }
    public int Sugar { get => _sugar; set => Set(ref _sugar, value); }
    public bool Pearls { get => _pearls; set => Set(ref _pearls, value); }
    public string Quantity { get => _quantity; set => Set(ref _quantity, value); }
    public string Message
    {
        get => _message;
        private set
        {
            if (Set(ref _message, value)) Notify(nameof(ChangeText));
        }
    }

    public string Cash
    {
        get => _cash;
        set
        {
            if (Set(ref _cash, value))
            {
                Message = "";
                Notify(nameof(ChangeText));
            }
        }
    }

    public string ChangeText
    {
        get
        {
            if (Message.Length > 0 || string.IsNullOrWhiteSpace(Cash)) return "";
            if (!TryReadCash(out long cash)) return "Nhập số tiền bằng chữ số.";
            decimal change = cash - Total;
            return change < 0
                ? $"Còn thiếu {Money(-change)}"
                : $"Tiền thừa {Money(change)}";
        }
    }

    private static string Money(decimal amount) => amount.ToString("N0", Vietnamese) + " đ";

    private bool TryReadCash(out long amount)
        => long.TryParse(Cash.Trim(), NumberStyles.None, Vietnamese, out amount);

    private void Add()
    {
        if (!int.TryParse(Quantity, out int quantity) || quantity is < 1 or > 99)
        {
            Message = "Nhập số lượng từ 1 đến 99 ly.";
            return;
        }

        _order.Add(new OrderLine(Product, Size == "L", Sugar, Ice, Pearls, quantity));
        Quantity = "1";
        Size = "M";
        Ice = IceLevels[0];
        Sugar = 100;
        Pearls = false;
        OrderChanged();
    }

    private void Remove(object? parameter)
    {
        if (parameter is OrderLine line)
        {
            _order.Remove(line);
            OrderChanged();
        }
    }

    private void Pay()
    {
        if (!TryReadCash(out long cash))
        {
            Message = "Nhập tiền khách đưa, ví dụ 100000.";
            return;
        }

        Receipt receipt;
        try
        {
            receipt = _payments.Pay(_order, cash);
        }
        catch (InvalidOperationException ex)
        {
            Message = ex.Message;
            return;
        }

        Cash = "";
        OrderChanged();
        Message = $"Đã thu đơn #{receipt.Id:000}. Trả lại {Money(receipt.Change)}.";
        Paid?.Invoke(receipt);
    }

    private void OrderChanged()
    {
        Message = "";
        Notify(nameof(Total));
        Notify(nameof(Cups));
        Notify(nameof(ChangeText));
    }
}
