namespace MocCafe.Models;

public sealed record Bar(string Label, decimal Value, decimal Maximum);

public sealed class SalesReport(IReadOnlyList<Receipt> receipts)
{
    public IReadOnlyList<Receipt> Receipts { get; } = receipts;
    public int Cups => Receipts.Sum(r => r.Lines.Sum(l => l.Quantity));
    public decimal Revenue => Receipts.Sum(r => r.Total);
    public decimal Average => Receipts.Count == 0 ? 0 : Revenue / Receipts.Count;
    public decimal? Cost => Receipts.Any(r => r.Cost == null) ? null : Receipts.Sum(r => r.Cost);
    public decimal? Profit => Revenue - Cost;
    public decimal Cash => Receipts.Where(r => r.Method == PaymentMethod.Cash).Sum(r => r.Total);
    public decimal Transfer => Revenue - Cash;
    public decimal Discount => Receipts.Sum(r => r.Subtotal - r.Total);
    public string PeakHour => Receipts.GroupBy(r => r.Time.Hour).OrderByDescending(g => g.Count())
        .Select(g => $"{g.Key:00}–{g.Key + 1:00}h · {g.Count()} đơn").FirstOrDefault() ?? "—";

    public IReadOnlyList<Bar> ByCashier
    {
        get
        {
            var total = Math.Max(1, Revenue);
            return Receipts.GroupBy(r => r.EmployeeId)
                .Select(g => new Bar($"#{g.Key} · {g.First().Cashier}", g.Sum(r => r.Total), total))
                .OrderByDescending(b => b.Value).ToList();
        }
    }

    public IReadOnlyList<ProductSales> ByProduct => Receipts.SelectMany(r => r.Lines)
        .GroupBy(l => l.Name)
        .Select(g => new ProductSales(g.Key, g.Sum(l => l.Quantity), g.Sum(l => l.Amount)))
        .OrderByDescending(p => p.Quantity).ToList();

    public IReadOnlyList<Bar> RevenueBars(DateTime from, DateTime to)
    {
        bool daily = from.Date != to.Date;
        var sums = Receipts.GroupBy(r => daily ? r.Time.Date : r.Time.Date.AddHours(r.Time.Hour))
            .ToDictionary(g => g.Key, g => g.Sum(r => r.Total));
        decimal max = Math.Max(1, sums.Values.DefaultIfEmpty().Max());
        var bars = new List<Bar>();
        if (!daily)
            return sums.OrderBy(p => p.Key).Select(p => new Bar(p.Key.ToString("HH'h'"), p.Value, max)).ToList();
        for (int day = 0; day <= (to.Date - from.Date).Days; day++)
        {
            var current = to.Date.AddDays(-day);
            bars.Add(new Bar(current.ToString("dd/MM"), sums.GetValueOrDefault(current), max));
        }
        return bars;
    }
}
