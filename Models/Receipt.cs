namespace MocCafe.Models;

public sealed class Receipt
{
    public Receipt(int id, DateTime time, IReadOnlyList<OrderLine> lines, decimal cash,
        OrderStatus status = OrderStatus.Waiting)
    {
        Id = id;
        Time = time;
        Status = status;

        // Giữ lại các dòng món khi đơn hiện tại được làm trống sau thanh toán.
        Lines = lines.ToList().AsReadOnly();
        Total = Lines.Sum(line => line.Amount);
        Cash = cash;
    }

    public int Id { get; }
    public DateTime Time { get; }
    public IReadOnlyList<OrderLine> Lines { get; }
    public decimal Total { get; }
    public decimal Cash { get; }
    public decimal Change => Cash - Total;
    public OrderStatus Status { get; internal set; }
}
