namespace MocCafe.Models;

public enum Role { QuanLy, NhanVien, PhaChe }

public sealed record Employee(int Id, string Name, string Login, Role Role, bool Locked, int Version)
{
    public string RoleName => Title(Role);
    public static string Title(Role role) => role switch
    {
        Role.QuanLy => "Quản lý",
        Role.NhanVien => "Thu ngân",
        Role.PhaChe => "Pha chế",
        _ => throw new InvalidOperationException("Vai trò không hợp lệ.")
    };

    public string Status => Locked ? "Đã khóa" : "Hoạt động";
    public override string ToString() => Name;
}

public sealed record Shift(int Id, int EmployeeId, string Name, DateTime Opened, DateTime? Closed,
    decimal Opening, decimal? Counted, decimal Cash, decimal Transfer, string Note)
{
    // Tiền chuyển khoản vào ngân hàng nên không cộng vào số tiền trong két.
    public decimal Expected => Opening + Cash;
    public decimal? Difference => Counted - Expected;
    public override string ToString() => $"#{Id} · {Name} · {Opened:dd/MM HH:mm}";
}
