namespace MocCafe.Models;

public sealed record Ingredient(int Id, string Name, string Unit, int Stock, int WarningLevel, decimal? Cost, bool IsSugar)
{
    // InventoryView.xaml dùng IsLow để đổi màu dòng nguyên liệu sắp hết.
    public bool IsLow => Stock <= WarningLevel;
    public string Status => Stock == 0 ? "Hết hàng" : IsLow ? "Sắp hết" : "Đủ hàng";
    public override string ToString() => $"{Name} ({Unit})";
}

public sealed record Supplier(int Id, string Name, string Phone, bool Active)
{
    public string Status => Active ? "Đang giao dịch" : "Tạm ngừng";
    public override string ToString() => Name;
}

public enum MovementType { Receive, Count, Waste }

public sealed record StockMovement(DateTime Time, string Ingredient, int Quantity, string Unit,
    string Reason, string Supplier, decimal? UnitPrice, string Operator, int? TicketId);
