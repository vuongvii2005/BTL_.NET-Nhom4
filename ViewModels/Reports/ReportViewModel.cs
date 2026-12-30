using System.Windows.Input;
using MocCafe.Commands;
using MocCafe.Helpers;
using MocCafe.Models;
using MocCafe.Repositories;
using MocCafe.Views;

namespace MocCafe.ViewModels.Reports;

public sealed class ReportViewModel : ObservableObject
{
    private readonly ISalesRepository _repository;
    private string _search = "";
    private IReadOnlyList<Receipt> _matches = [];
    private int _page;
    private const int PageSize = 25;

    public ReportViewModel(ISalesRepository repository, bool isManager)
    {
        _repository = repository;
        IsManager = isManager;
        Filter = new RelayCommand(Apply);
        Page = new RelayCommand(value =>
        {
            _page = Math.Clamp(_page + int.Parse((string)value!), 0, Pages - 1);
            Notify(nameof(PageLabel));
            Notify(nameof(History));
        });
        Print = new RelayCommand(item => Documents.Print((Receipt)item!));
        PrintReport = new RelayCommand(() => Documents.PrintReport(Sales, Period));
        Export = new RelayCommand(() => Documents.Export(Sales, Period));
    }

    public bool IsManager { get; }
    public DateTime? From { get; set; } = DateTime.Today;
    public DateTime? To { get; set; } = DateTime.Today;
    public int? ShiftId { get; set; }
    public List<Shift> Shifts { get; private set; } = [];
    public SalesReport Sales { get; private set; } = new([]);
    public IReadOnlyList<Bar> Bars { get; private set; } = [];
    public string Period { get; private set; } = "";
    public string Search
    {
        get => _search;
        set
        {
            if (!Set(ref _search, value)) return;
            _page = 0;
            UpdateHistory();
            Notify(nameof(History));
            Notify(nameof(MatchCount));
            Notify(nameof(PageLabel));
        }
    }
    public int MatchCount => _matches.Count;
    public IEnumerable<Receipt> History => _matches.Skip(_page * PageSize).Take(PageSize);
    public int Pages => Math.Max(1, (MatchCount + PageSize - 1) / PageSize);
    public string PageLabel => $"Trang {_page + 1} / {Pages}";
    public ICommand Filter { get; }
    public ICommand Page { get; }
    public ICommand Print { get; }
    public ICommand PrintReport { get; }
    public ICommand Export { get; }

    private DateTime _start = DateTime.Today;
    private DateTime _end = DateTime.Today;
    private int? _shift;

    private void Apply(object? parameter)
    {
        DateTime end = DateTime.Today;
        switch (parameter)
        {
            case "day": From = To = end; ShiftId = null; break;
            case "week": From = end.AddDays(-6); To = end; ShiftId = null; break;
            case "month": From = new DateTime(end.Year, end.Month, 1); To = end; ShiftId = null; break;
            case "allShifts": ShiftId = null; break;
        }
        if (From is not DateTime from || To is not DateTime to || to < from ||
            (to - from).TotalDays > 365 || to.Date == DateTime.MaxValue.Date)
            throw new InvalidOperationException("Chọn khoảng thời gian hợp lệ, tối đa 366 ngày.");
        _start = from;
        _end = to;
        _shift = ShiftId;
        _page = 0;
        Refresh(Shifts);
    }

    public void Refresh(List<Shift> shifts)
    {
        Shifts = shifts;
        if (IsManager)
        {
            Sales = new SalesReport(_repository.Sales(_start, _end, _shift));
            Bars = Sales.RevenueBars(_start, _end);
            Period = $"{_start:dd/MM/yyyy} – {_end:dd/MM/yyyy}" + (_shift == null ? " · Tất cả ca" : $" · Ca #{_shift}");
        }
        else if (shifts.SingleOrDefault() is { } current)
        {
            // Ca có thể qua đêm nên lấy hóa đơn từ ngày mở ca, lọc đúng mã ca đó.
            Sales = new SalesReport(_repository.Sales(current.Opened.Date, DateTime.Today, current.Id));
            Period = $"Ca #{current.Id} · Từ {current.Opened:HH:mm dd/MM/yyyy}";
        }
        else
        {
            Sales = new SalesReport([]);
            Period = "Mở ca để xem hóa đơn.";
        }
        UpdateHistory();
        Notify("");
    }

    private void UpdateHistory()
    {
        string term = Search.Trim();
        // Tìm trên cả danh sách hóa đơn rồi mới chia trang.
        _matches = term.Length == 0 ? Sales.Receipts : Sales.Receipts.Where(bill =>
            $"#{bill.Id:000}".Contains(term) || bill.Location.Contains(term, StringComparison.CurrentCultureIgnoreCase)
            || bill.Customer.Contains(term, StringComparison.CurrentCultureIgnoreCase)).ToList();
        _page = Math.Min(_page, Pages - 1);
    }
}
