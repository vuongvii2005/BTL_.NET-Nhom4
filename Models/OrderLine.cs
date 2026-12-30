namespace MocCafe.Models;

public sealed record OrderLine(Product Product, bool Large, int Sugar, string Ice, Topping? Topping, int Quantity, string Note)
{
    public decimal UnitPrice => (Large ? Product.LargePrice : Product.Price) + (Topping?.Price ?? 0);
    public decimal Amount => UnitPrice * Quantity;
    public string Options => Detail(Large ? "L" : "M", Sugar, Ice, Topping?.Name, Note);

    public static string Detail(string size, int sugar, string ice, string? topping, string note)
        => $"{size} · {sugar}% đường · {ice}" + (string.IsNullOrEmpty(topping) ? "" : $" · {topping}")
            + (note.Length == 0 ? "" : $" · {note}");
}

public sealed record SoldLine(int Id, int TicketId, string Name, string Options, int Quantity,
    decimal UnitPrice, decimal? UnitCost)
{
    public decimal Amount => UnitPrice * Quantity;
    public int PaidBefore { get; init; }
    public string Description => $"{Quantity} × {Name}   {Options}";
}

public sealed record CafeTable(int Id, string Area, string Name)
{
    public override string ToString() => Id <= 0 ? Name : $"{Area} · {Name}";
}

public sealed record Ticket(int Id, DateTime Time, string Location, OrderStatus Status, IReadOnlyList<SoldLine> Lines)
{
    public string Details => string.Join(Environment.NewLine, Lines.Select(line => line.Description));
    public string State => Status switch
    {
        OrderStatus.Waiting => "Chờ pha",
        OrderStatus.Making => "Đang pha",
        OrderStatus.Ready => "Chờ giao",
        _ => "Đã giao"
    };
    public string NextAction => Status switch
    {
        OrderStatus.Waiting => "Bắt đầu pha",
        OrderStatus.Making => "Pha xong",
        _ => "Đã giao khách"
    };
}
