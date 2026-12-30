namespace MocCafe.Models;

public sealed record Customer(int Id, string Name, string Phone, int Points)
{
    public override string ToString() => $"{Name} · {Phone} · {Points} điểm";
}

public sealed record Promotion(int Id, string Code, int Percent, decimal Minimum, DateTime From, DateTime To, bool Active)
{
    public bool Current => Active && From.Date <= DateTime.Today && To.Date >= DateTime.Today;
    public string Status => Current ? "Áp dụng" : !Active ? "Tắt" : From.Date > DateTime.Today ? "Sắp diễn ra" : "Đã hết hạn";
    public override string ToString() => $"{Code} · −{Percent}% từ {Minimum:N0} đ";
}
