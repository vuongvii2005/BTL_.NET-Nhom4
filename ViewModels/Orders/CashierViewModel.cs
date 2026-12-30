using System.Windows.Input;
using MocCafe.Commands;
using MocCafe.Helpers;
using MocCafe.Models;
using MocCafe.Repositories;
using MocCafe.Services;
using MocCafe.Views;
using MocCafe.Views.Orders;

namespace MocCafe.ViewModels.Orders;

public sealed record MenuTile(Product Product, int Available, bool CanMake)
{
    public string Name => Product.Name;
    public string Stock => Available > 0 ? $"Còn {Available} ly M" : CanMake ? "Đổi cỡ hoặc đường" : "Hết nguyên liệu";
}

public sealed record TableTile(CafeTable Table, decimal Open, int DraftCount, bool Occupied)
{
    public string Status => Occupied ? $"{Open:N0} đ" : DraftCount > 0 ? "Đơn tạm" : "Trống";
}

public sealed class CashierViewModel : ObservableObject
{
    private readonly ISalesRepository _sales;
    private readonly Action _refresh;
    private readonly string? _bin;
    private readonly string? _account;
    private readonly Dictionary<int, List<OrderLine>> _drafts = [];
    private readonly List<CafeTable> _takeaways = [new(0, "", "Mang đi")];
    private IReadOnlyList<CafeTable> _tables = [];
    private ILookup<int, SoldLine> _open = Array.Empty<SoldLine>().ToLookup(x => 0);
    private Catalog _catalog = new([], [], []);
    private string _search = "";
    private string _group = "Tất cả";
    private int _id;
    private int _next = -1;

    public CashierViewModel(ISalesRepository sales, Action refresh, string? bin, string? account)
    {
        _sales = sales;
        _refresh = refresh;
        _bin = bin;
        _account = account;
        Choose = new RelayCommand(value => Select(((CafeTable)value!).Id));
        NewOrder = new RelayCommand(() =>
        {
            var order = new CafeTable(_next, "", $"Mang đi #{1 - _next}");
            _next--;
            _takeaways.Add(order);
            Select(order.Id);
        });
        Add = new RelayCommand(value => Edit(new OrderLine((Product)value!, false, 100, "Đá thường", null, 1, ""), -1));
        EditLine = new RelayCommand(value =>
        {
            var line = (OrderLine)value!;
            var product = _catalog.Products.FirstOrDefault(p => p.Id == line.Product.Id && p.Active)
                ?? throw new InvalidOperationException("Món đã ngừng bán. Xóa dòng này để tiếp tục.");
            Edit(line with { Product = product }, Index(line));
        });
        Plus = new RelayCommand(value => Change((OrderLine)value!, 1));
        Minus = new RelayCommand(value => Change((OrderLine)value!, -1));
        Remove = new RelayCommand(value => { Draft.RemoveAt(Index((OrderLine)value!)); Changed(); });
        Send = new RelayCommand(() =>
        {
            _sales.Send(_id, Draft);
            Complete("Đã gửi món đến quầy pha chế.");
        });
        Pay = new RelayCommand(value => Checkout(value as string == "split"));
        Move = new RelayCommand(MoveTable);
        CloseDraft = new RelayCommand(() =>
        {
            if (Draft.Count != 0) throw new InvalidOperationException("Xóa các món mới trước khi đóng đơn tạm.");
            RemoveTakeaway();
        });
    }

    public event Action? TableSelected;
    public ICommand Choose { get; }
    public ICommand NewOrder { get; }
    public ICommand Add { get; }
    public ICommand EditLine { get; }
    public ICommand Plus { get; }
    public ICommand Minus { get; }
    public ICommand Remove { get; }
    public ICommand Send { get; }
    public ICommand Pay { get; }
    public ICommand Move { get; }
    public ICommand CloseDraft { get; }
    public bool HasDrafts => _drafts.Values.Any(d => d.Count > 0);
    public bool IsTable => _id > 0;
    public bool ExtraDraft => _id < 0;
    public string Message { get; private set; } = "";
    public string Search { get => _search; set { if (Set(ref _search, value)) Notify(nameof(Menu)); } }
    public string Group
    {
        get => _group;
        set { if (value != null && Set(ref _group, value)) Notify(nameof(Menu)); }
    }
    public string[] Groups { get; private set; } = ["Tất cả"];
    public IReadOnlyList<Customer> Customers { get; private set; } = [];
    public IReadOnlyList<Promotion> Promotions { get; private set; } = [];
    public IReadOnlyList<TableTile> Tables => _tables.Select(t => new TableTile(t, _open[t.Id].Sum(l => l.Amount),
        _drafts.GetValueOrDefault(t.Id)?.Count ?? 0, _open.Contains(t.Id))).ToList();
    public IReadOnlyList<CafeTable> Takeaways => _takeaways.ToArray();
    public CafeTable Current => _id > 0 ? _tables.Single(t => t.Id == _id) : _takeaways.Single(t => t.Id == _id);
    public IReadOnlyList<SoldLine> Served => _open[_id].ToList();
    private List<OrderLine> Draft
    {
        get
        {
            if (!_drafts.TryGetValue(_id, out var draft)) _drafts[_id] = draft = [];
            return draft;
        }
    }
    public IReadOnlyList<OrderLine> Cart => Draft.ToArray();
    public int Cups => Draft.Sum(l => l.Quantity) + Served.Sum(l => l.Quantity);
    public decimal Total => Draft.Sum(l => l.Amount) + Served.Sum(l => l.Amount);
    public bool ShiftOpen { get; private set; }
    public bool HasItems => Cups > 0;
    public bool CanPay => ShiftOpen && HasItems;
    public bool CanSend => ShiftOpen && IsTable && Draft.Count > 0;
    public bool CanSplit => ShiftOpen && Served.Count > 0 && Draft.Count == 0;
    public List<MenuTile> Menu
    {
        get
        {
            var inventory = new InventoryService(_catalog);
            Dictionary<int, int> reserved;
            try { reserved = inventory.CalculateRequirements(Draft); }
            catch (InvalidOperationException) { reserved = []; }
            return _catalog.Products.Where(p => p.Active && (Group == "Tất cả" || Group == p.Group) &&
                p.Name.Contains(Search.Trim(), StringComparison.CurrentCultureIgnoreCase))
                .Select(p =>
                {
                    var cup = new OrderLine(p, false, 100, "Đá thường", null, 1, "");
                    int available = inventory.Available(cup, reserved);
                    bool canMake = available > 0 || inventory.Available(cup with { Sugar = 0 }, reserved) > 0
                        || inventory.Available(cup with { Large = true, Sugar = 0 }, reserved) > 0;
                    return new MenuTile(p, available, canMake);
                })
                .ToList();
        }
    }

    public void Refresh(bool shiftOpen, Catalog catalog, IReadOnlyList<Customer> customers, IReadOnlyList<Promotion> promotions)
    {
        ShiftOpen = shiftOpen;
        _catalog = catalog;
        Customers = customers;
        Promotions = promotions;
        Groups = catalog.Products.Where(p => p.Active).Select(p => p.Group).Distinct().Prepend("Tất cả").ToArray();
        if (!Groups.Contains(Group)) _group = "Tất cả";
        _tables = _sales.Tables();
        _open = _sales.OpenLines().ToLookup(x => x.TableId, x => x.Line);
        Notify("");
    }

    public void Select(int id)
    {
        _id = id;
        Changed();
        TableSelected?.Invoke();
    }

    private void RemoveTakeaway()
    {
        if (!ExtraDraft) return;
        _takeaways.Remove(Current);
        _drafts.Remove(_id);
        Select(0);
    }

    private void Changed()
    {
        Message = "";
        Notify("");
    }

    private int Index(OrderLine line) => Draft.FindIndex(item => ReferenceEquals(item, line));

    private void Edit(OrderLine line, int index)
    {
        var edited = OrderDialogs.Customize(line, _catalog, Draft.Where((_, i) => i != index));
        if (edited == null) return;
        if (index < 0) Draft.Add(edited);
        else Draft[index] = edited;
        Changed();
    }

    private void Change(OrderLine line, int delta)
    {
        int index = Index(line);
        if (line.Quantity + delta < 1) Draft.RemoveAt(index);
        else
        {
            var changed = line with { Quantity = line.Quantity + delta };
            if (delta > 0)
                new InventoryService(_catalog).CalculateRequirements(Draft.Where((_, i) => i != index).Append(changed));
            Draft[index] = changed;
        }
        Changed();
    }

    private void MoveTable()
    {
        if (!CanSplit) throw new InvalidOperationException("Cần gửi món mới trước khi chuyển bàn.");
        var targets = Tables.Where(t => t.Table.Id != _id).ToList();
        if (targets.Count == 0) throw new InvalidOperationException("Không còn bàn khác.");
        var form = new Editor("Chuyển hoặc ghép bàn", "Xác nhận");
        var choice = form.Select("Bàn đích", targets.Select(t => $"{t.Table} · {t.Status}"));
        form.Info("Các món chưa thanh toán sẽ chuyển sang bàn đích, gộp với món đã có tại bàn.");
        var before = Served;
        if (form.Submit(() => _sales.Move(_id, targets[choice.SelectedIndex].Table.Id, before)))
        {
            Select(targets[choice.SelectedIndex].Table.Id);
            _refresh();
        }
    }

    private void Checkout(bool split)
    {
        var selection = split ? OrderDialogs.Split(Served) : Served;
        if (selection == null) return;
        var request = new Checkout(Math.Max(0, _id), Cart, selection, null, null, 0, PaymentMethod.Cash, 0, 0);
        string message = "";
        if (OrderDialogs.Pay(request, Customers, Promotions, _bin, _account, payment =>
        {
            int id = _sales.Pay(payment);
            message = $"Đã thu #{id:000} · Trả lại {payment.Received - payment.ExpectedTotal:N0} đ";
        })) Complete(message);
    }

    private void Complete(string message)
    {
        Draft.Clear();
        RemoveTakeaway();
        Message = message;
        Notify("");
        _refresh();
    }
}
