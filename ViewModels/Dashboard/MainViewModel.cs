using System.Windows.Input;
using MocCafe.Commands;
using MocCafe.Helpers;
using MocCafe.Models;
using MocCafe.Repositories;
using MocCafe.Services;
using MocCafe.ViewModels.Orders;
using MocCafe.ViewModels.Reports;
using MocCafe.Views;

namespace MocCafe.ViewModels.Dashboard;

public sealed class MainViewModel : ObservableObject
{
    private readonly ICatalogRepository _catalog;
    private readonly ISalesRepository _sales;
    private readonly CustomerRepository _members;
    private string _customerSearch = "";

    public MainViewModel(Session session, string? bin = null, string? account = null)
    {
        Session = session;
        _catalog = new CatalogRepository(session);
        _sales = new SalesRepository(session);
        _members = new CustomerRepository(session);
        var dialogs = new ManagementDialogs(session, _catalog, _sales, _members);
        // Thêm khách ở quầy xong, form Customer trả lại số điện thoại để chọn khách cho đơn này.
        Cashier = new CashierViewModel(_sales, Refresh, phone => dialogs.Customer(null, phone), bin, account);
        Report = new ReportViewModel(_sales, session.IsManager);

        // Bấm Thêm thì không có dòng nào truyền vào. Bấm Sửa thì nhận đúng dòng đã chọn.
        ICommand Edit<T>(Func<T?, bool> show) where T : class =>
            new RelayCommand(value => { if (show(value as T)) Refresh(); });
        Employee = new RelayCommand(value =>
        {
            if (value is Employee e && e.Id == session.User.Id && Cashier.HasDrafts)
                throw new InvalidOperationException("Cần xử lý các đơn tạm trước khi đổi tài khoản.");
            if (!dialogs.Employee(value as Employee)) return;
            if (value is Employee self && self.Id == session.User.Id) SignOut?.Invoke();
            else Refresh();
        });
        ChangeShift = new RelayCommand(() =>
        {
            var shift = ActiveShift;
            if (shift != null && Cashier.HasDrafts)
                throw new InvalidOperationException("Vui lòng xử lý các đơn tạm trước khi đóng ca.");
            // ManagementDialogs.Shift lưu ca. Nếu bấm hủy thì dừng ở đây.
            if (!dialogs.Shift(shift)) return;
            // Mở ca thì tải lại dữ liệu. Kết ca thì SignOut gọi ShowLogin bên MainWindow.
            if (shift == null) Refresh();
            else SignOut?.Invoke();
        });
        MyShift = new RelayCommand(() =>
        {
            Refresh();
            if (ActiveShift is { } shift) ManagementDialogs.ShowShift(shift);
            else ChangeShift.Execute(null);
        });
        Table = Edit<CafeTable>(dialogs.Table);
        Customer = Edit<Customer>(customer => dialogs.Customer(customer) != null);
        Promotion = Edit<Promotion>(dialogs.Promotion);
        Supplier = Edit<Supplier>(dialogs.Supplier);
        Ingredient = Edit<Ingredient>(dialogs.Ingredient);
        Product = Edit<Product>(p => dialogs.Product(p, Catalog.Ingredients));
        Topping = Edit<Topping>(t => dialogs.Topping(t, Catalog.Ingredients));
        Ledger = new RelayCommand(item => dialogs.Ledger(Selected(item)));
        // Nhập hàng, kiểm kho và xuất hủy đều mở ManagementDialogs.AdjustStock.
        ICommand Stock(MovementType type) => new RelayCommand(item =>
        {
            if (dialogs.AdjustStock(Selected(item), type)) Refresh();
        });
        Receive = Stock(MovementType.Receive);
        Count = Stock(MovementType.Count);
        Waste = Stock(MovementType.Waste);
        // Nút trên phiếu pha chế gọi SalesRepository.Advance để chuyển đơn sang cột tiếp theo.
        Advance = new RelayCommand(value => { _sales.Advance((Ticket)value!); Refresh(); });
        Reload = new RelayCommand(Refresh);
        Refresh();
    }

    private static Ingredient Selected(object? item) => item as Ingredient
        ?? throw new InvalidOperationException("Hãy chọn nguyên liệu trong bảng.");

    public event Action? SignOut;
    public Session Session { get; }
    public CashierViewModel Cashier { get; }
    public ReportViewModel Report { get; }
    public Catalog Catalog { get; private set; } = new([], [], []);
    public List<Supplier> Suppliers { get; private set; } = [];
    public List<Employee> Employees { get; private set; } = [];
    public List<Shift> Shifts { get; private set; } = [];
    public List<Ticket> Pending { get; private set; } = [];
    public IEnumerable<Ticket> Waiting => Pending.Where(t => t.Status == OrderStatus.Waiting);
    public IEnumerable<Ticket> Making => Pending.Where(t => t.Status == OrderStatus.Making);
    public IEnumerable<Ticket> Ready => Pending.Where(t => t.Status == OrderStatus.Ready);
    public Shift? ActiveShift => Shifts.FirstOrDefault(s => s.EmployeeId == Session.User.Id && s.Closed == null);
    public bool NeedsOpeningShift => Session.CanSell && ActiveShift == null;
    public string ShiftAction => ActiveShift == null ? "Mở ca" : "Kết ca";
    public string ShiftLabel => !Session.CanSell ? "Quầy pha chế" : ActiveShift is { } s
        ? $"Ca #{s.Id} · Mở lúc {s.Opened:HH:mm dd/MM}" : "Chưa mở ca";
    public string Source => Session.IsDemo ? "Dùng thử · Không lưu khi thoát" : "MySQL";
    public string CustomerSearch
    {
        get => _customerSearch;
        set { if (Set(ref _customerSearch, value)) Notify(nameof(Customers)); }
    }
    public IEnumerable<Customer> Customers => Cashier.Customers.Where(c =>
        c.Name.Contains(CustomerSearch.Trim(), StringComparison.CurrentCultureIgnoreCase) ||
        c.Phone.Contains(CustomerSearch.Trim()));

    public ICommand Reload { get; }
    public ICommand ChangeShift { get; }
    public ICommand MyShift { get; }
    public ICommand Employee { get; }
    public ICommand Advance { get; }
    public ICommand Table { get; }
    public ICommand Customer { get; }
    public ICommand Promotion { get; }
    public ICommand Product { get; }
    public ICommand Topping { get; }
    public ICommand Supplier { get; }
    public ICommand Ingredient { get; }
    public ICommand Receive { get; }
    public ICommand Count { get; }
    public ICommand Waste { get; }
    public ICommand Ledger { get; }

    public void RefreshQueue()
    {
        Pending = _sales.Pending();
        Notify(nameof(Pending));
        Notify(nameof(Waiting));
        Notify(nameof(Making));
        Notify(nameof(Ready));
    }

    private void Refresh()
    {
        Pending = _sales.Pending();
        if (Session.CanSell)
        {
            Shifts = Session.Shifts();
            Catalog = _catalog.GetCatalog();
            // Đưa dữ liệu mới về tab Thu ngân sau khi lưu hoặc bấm Tải lại.
            Cashier.Refresh(ActiveShift != null, Catalog, _members.Customers(), _members.Promotions());
            Report.Refresh(Shifts);
        }
        if (Session.IsManager)
        {
            Employees = Session.Employees();
            Suppliers = _catalog.Suppliers();
        }
        Notify("");
    }
}
