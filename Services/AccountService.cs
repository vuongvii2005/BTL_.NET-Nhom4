using System.Data.Common;
using System.Security.Cryptography;
using MocCafe.Models;
using MocCafe.Repositories;

namespace MocCafe.Services;

public sealed class AccountService(CafeDatabase database)
{
    public bool NeedsManager => database.Read(NoManager);

    private static bool NoManager(Sql db)
        => db.Count($"SELECT COUNT(*) FROM NhanVien WHERE VaiTro='QuanLy'") == 0;

    private static byte[] Derive(string password, byte[] salt)
        => Rfc2898DeriveBytes.Pbkdf2(password, salt, 600_000, HashAlgorithmName.SHA256, 32);

    private static string Hash(string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length is < 8 or > 128)
            throw new InvalidOperationException("Mật khẩu cần từ 8 đến 128 ký tự.");
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        return $"v1.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(Derive(password, salt))}";
    }

    private static bool Matches(string password, string stored)
    {
        if (stored.Split('.') is not ["v1", var salt, var key] || password.Length > 128) return false;
        try
        {
            return CryptographicOperations.FixedTimeEquals(Derive(password, Convert.FromBase64String(salt)),
                Convert.FromBase64String(key));
        }
        catch (FormatException) { return false; }
    }

    public void CreateManager(string name, string login, string password) => database.Write(db =>
    {
        if (!NoManager(db)) throw new InvalidOperationException("Đã có tài khoản quản lý.");
        Save(db, 0, name, login, Role.QuanLy, false, password);
    });

    public Session SignIn(string login, string password)
    {
        var account = database.Read(db => db.List($"""
            SELECT Id,HoTen,TenDangNhap,VaiTro,BiKhoa,Phien,MatKhauBam FROM NhanVien
            WHERE TenDangNhap={login.Trim()} AND BiKhoa=0
            """, r => (User: ReadEmployee(r), Key: r.GetString(6))).SingleOrDefault());
        if (account.User == null || !Matches(password, account.Key))
            throw new InvalidOperationException("Sai tên đăng nhập, mật khẩu hoặc tài khoản đã khóa.");
        // MainWindow chuyển phiên này cho MainViewModel để biết ai đang dùng app.
        return new Session(database, account.User);
    }

    internal static Employee ReadEmployee(DbDataReader r) => new(r.GetInt32(0), r.GetString(1), r.GetString(2),
        Enum.Parse<Role>(r.GetString(3)), r.GetBoolean(4), r.GetInt32(5));

    internal static void Save(Sql db, int id, string name, string login, Role role, bool locked, string password)
    {
        name = name.Trim();
        login = login.Trim();
        if (name.Length is 0 or > 100 || login.Length is 0 or > 50 || login.Any(char.IsWhiteSpace)
            || !Enum.IsDefined(role) || login.Equals("moccafe_demo", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Kiểm tra họ tên, vai trò và tên đăng nhập không có khoảng trắng.");
        if (id == 0)
        {
            db.Execute($"""
                INSERT INTO NhanVien(HoTen,TenDangNhap,VaiTro,BiKhoa,MatKhauBam)
                VALUES({name},{login},{role.ToString()},{locked},{Hash(password)})
                """);
            return;
        }
        if (db.Count($"SELECT COUNT(*) FROM CaLam WHERE NhanVienId={id} AND Dong IS NULL") != 0)
            throw new InvalidOperationException("Cần kết ca của nhân viên trước khi chỉnh sửa.");
        string? hash = password.Length == 0 ? null : Hash(password);
        if (db.Execute($"""
            UPDATE NhanVien SET HoTen={name},TenDangNhap={login},VaiTro={role.ToString()},
                BiKhoa={locked},MatKhauBam=COALESCE({hash},MatKhauBam),Phien=Phien+1
            WHERE Id={id} AND TenDangNhap<>'moccafe_demo'
            """) != 1) throw new InvalidOperationException("Không tìm thấy nhân viên.");
    }
}
