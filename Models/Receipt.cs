namespace MocCafe.Models;

public enum PaymentMethod { Cash, Transfer }

public sealed record Payment(decimal Subtotal, decimal Discount, int PointsUsed, int PointsEarned)
{
    public decimal Total => Subtotal - Discount - PointsUsed * 1000m;

    public static Payment Quote(decimal subtotal, Promotion? promo, Customer? customer, int points)
    {
        Validate.Money(subtotal);
        if (promo != null && (!promo.Current || promo.Minimum > subtotal))
            throw new InvalidOperationException("Khuyến mãi hết hiệu lực hoặc đơn chưa đủ giá trị tối thiểu.");
        // Giảm theo khuyến mãi trước, sau đó mới trừ điểm khách muốn dùng.
        decimal discount = decimal.Round(subtotal * (promo?.Percent ?? 0) / 100, 0, MidpointRounding.AwayFromZero);
        if (points < 0 || points > (customer?.Points ?? 0) || points * 1000m > subtotal - discount)
            throw new InvalidOperationException("Điểm sử dụng vượt số dư hoặc số tiền phải trả.");
        decimal total = subtotal - discount - points * 1000m;
        return new Payment(subtotal, discount, points, customer == null ? 0 : (int)(total / 10000));
    }
}

public sealed record Checkout(int TableId, IReadOnlyList<OrderLine> NewLines, IReadOnlyList<SoldLine> Served,
    Customer? Customer, Promotion? Promotion, int Points, PaymentMethod Method, decimal Received, decimal ExpectedTotal)
{
    public string RequestId { get; } = Guid.NewGuid().ToString("N");
}

public sealed record Receipt(int Id, DateTime Time, int ShiftId, int EmployeeId, string Cashier, string Location, string Customer,
    PaymentMethod Method, decimal Total, decimal Received, string Code, decimal Discount, int PointsUsed,
    int PointsEarned, IReadOnlyList<SoldLine> Lines)
{
    public decimal Change => Received - Total;
    public decimal Subtotal => Lines.Sum(l => l.Amount);
    public string MethodName => Method == PaymentMethod.Cash ? "Tiền mặt" : "Chuyển khoản";
    public decimal? Cost => Lines.Any(l => l.UnitCost == null) ? null : Lines.Sum(l => l.UnitCost * l.Quantity);
    public string Details => string.Join(Environment.NewLine, Lines.Select(l => l.Description));
}
