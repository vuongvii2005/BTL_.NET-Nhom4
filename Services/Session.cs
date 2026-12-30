using MocCafe.Models;
using MocCafe.Repositories;

namespace MocCafe.Services;

public sealed class Session
{
    private readonly CafeDatabase _database;

    internal Session(CafeDatabase database, Employee user)
    {
        _database = database;
        User = user;
    }

    public Employee User { get; }
    public bool IsManager => User.Role == Role.QuanLy;
    public bool IsCashier => User.Role == Role.NhanVien;
    public bool CanSell => IsManager || IsCashier;
    public bool CanMake => User.Role is Role.QuanLy or Role.PhaChe;
    public bool IsDemo => _database.IsDemo;

    private void Authorize(Sql db, bool allowed)
    {
        if (!allowed) throw new InvalidOperationException("Bạn không có quyền thực hiện thao tác này.");
        // Nếu quản lý vừa sửa hoặc khóa tài khoản thì phiên đăng nhập cũ không dùng tiếp được.
        if (db.Count($"SELECT COUNT(*) FROM NhanVien WHERE Id={User.Id} AND BiKhoa=0 AND Phien={User.Version}") != 1)
            throw new InvalidOperationException("Tài khoản đã thay đổi. Vui lòng đăng nhập lại.");
    }

    internal T Read<T>(bool allowed, Func<Sql,T> read) => _database.Read(db =>
    {
        Authorize(db, allowed);
        return read(db);
    });

    internal void Write(bool allowed, Action<Sql> change) => _database.Write(db =>
    {
        Authorize(db, allowed);
        change(db);
    });

    public List<Employee> Employees() => Read(IsManager, db => db.List($"""
        SELECT Id,HoTen,TenDangNhap,VaiTro,BiKhoa,Phien FROM NhanVien
        WHERE TenDangNhap<>'moccafe_demo' ORDER BY HoTen
        """, AccountService.ReadEmployee));

    public void SaveEmployee(int id, string name, string login, Role role, bool locked, string password)
        => Write(IsManager, db =>
        {
            if (id == User.Id && (locked || role != Role.QuanLy))
                throw new InvalidOperationException("Không thể khóa hoặc hạ quyền tài khoản đang dùng.");
            AccountService.Save(db, id, name, login, role, locked, password);
        });

    // Quản lý xem được các ca. Thu ngân chỉ lấy ca mình đang mở.
    public List<Shift> Shifts() => Read(CanSell, db => db.List($"""
        SELECT c.Id,c.NhanVienId,n.HoTen,c.Mo,c.Dong,c.TienDau,c.TienDem,
            COALESCE(SUM(CASE WHEN h.PhuongThuc='Cash' THEN h.TongTien ELSE 0 END),0),
            COALESCE(SUM(CASE WHEN h.PhuongThuc='Transfer' THEN h.TongTien ELSE 0 END),0),COALESCE(c.GhiChu,'')
        FROM CaLam c JOIN NhanVien n ON c.NhanVienId=n.Id LEFT JOIN HoaDon h ON h.CaId=c.Id
        WHERE ({IsManager} OR (c.NhanVienId={User.Id} AND c.Dong IS NULL))
        GROUP BY c.Id,c.NhanVienId,n.HoTen,c.Mo,c.Dong,c.TienDau,c.TienDem,c.GhiChu
        ORDER BY c.Id DESC
        """, r => new Shift(r.GetInt32(0), r.GetInt32(1), r.GetString(2), r.GetDateTime(3),
            r.IsDBNull(4) ? null : r.GetDateTime(4), r.GetDecimal(5), r.IsDBNull(6) ? null : r.GetDecimal(6),
            r.GetDecimal(7), r.GetDecimal(8), r.GetString(9))));

    public void OpenShift(decimal opening) => Write(CanSell, db =>
    {
        Validate.Money(opening);
        if (db.Count($"SELECT COUNT(*) FROM CaLam WHERE NhanVienId={User.Id} AND Dong IS NULL") > 0)
            throw new InvalidOperationException("Bạn đã có ca đang mở.");
        db.Execute($"INSERT INTO CaLam(NhanVienId,Mo,TienDau) VALUES({User.Id},{DateTime.Now},{opening})");
    });

    // Gửi món và thu tiền đều phải lấy được mã ca của người đang đăng nhập.
    internal int RequireShift(Sql db)
    {
        var shift = db.List($"SELECT Id FROM CaLam WHERE NhanVienId={User.Id} AND Dong IS NULL", r => r.GetInt32(0))
            .SingleOrDefault();
        if (shift == 0) throw new InvalidOperationException("Hãy mở ca trước khi bán hàng.");
        return shift;
    }

    public void CloseShift(int id, decimal counted, string note) => Write(CanSell, db =>
    {
        Validate.Money(counted);
        if (note.Length > 255 || id != RequireShift(db))
            throw new InvalidOperationException("Kiểm tra lại ca và ghi chú bàn giao.");
        db.Execute($"UPDATE CaLam SET Dong={DateTime.Now},TienDem={counted},GhiChu={note} WHERE Id={id}");
    });
}
