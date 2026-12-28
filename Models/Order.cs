using System.Collections.ObjectModel;

namespace MocCafe.Models;

public sealed class Order
{
    private readonly ObservableCollection<OrderLine> _lines = new();

    public Order()
    {
        Lines = new ReadOnlyObservableCollection<OrderLine>(_lines);
    }

    public ReadOnlyObservableCollection<OrderLine> Lines { get; }

    public decimal Total => _lines.Sum(line => line.Amount);

    public void Add(OrderLine line)
    {
        if (line.Quantity is < 1 or > 99 || line.Sugar is < 0 or > 100)
        {
            throw new InvalidOperationException("Kiểm tra số lượng và mức đường.");
        }

        _lines.Add(line);
    }

    public void Remove(OrderLine line) => _lines.Remove(line);

    internal void Clear() => _lines.Clear();
}
