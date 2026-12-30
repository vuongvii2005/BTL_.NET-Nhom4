using MocCafe.Models;
using MocCafe.Services;

namespace MocCafe.Repositories;

public sealed class CustomerRepository(Session session)
{
    public List<Customer> Customers() => session.Read(session.CanSell, db => Customers(db, null));
    public List<Promotion> Promotions() => session.Read(session.CanSell, db => Promotions(db, null));

    internal static List<Customer> Customers(Sql db, int? id) => db.List($"""
        SELECT Id,HoTen,DienThoai,Diem FROM KhachHang WHERE ({id} IS NULL OR Id={id}) ORDER BY HoTen
        """, r => new Customer(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetInt32(3)));

    internal static List<Promotion> Promotions(Sql db, int? id) => db.List($"""
        SELECT Id,Ma,PhanTram,ToiThieu,TuNgay,DenNgay,KichHoat FROM KhuyenMai
        WHERE ({id} IS NULL OR Id={id}) ORDER BY Id DESC
        """, r => new Promotion(r.GetInt32(0), r.GetString(1), r.GetInt32(2), r.GetDecimal(3),
            r.GetDateTime(4), r.GetDateTime(5), r.GetBoolean(6)));

    public void SaveCustomer(int id, string name, string phone) => session.Write(id == 0 ? session.CanSell : session.IsManager, db =>
    {
        Validate.Text(name, 100);
        if (phone.Length is < 8 or > 15 || !phone.All(char.IsAsciiDigit))
            throw new InvalidOperationException("Số điện thoại cần từ 8 đến 15 chữ số.");
        if (id == 0)
            db.Execute($"INSERT INTO KhachHang(HoTen,DienThoai) VALUES({name},{phone})");
        else
            db.Execute($"UPDATE KhachHang SET HoTen={name},DienThoai={phone} WHERE Id={id}");
    });

    public void SavePromotion(Promotion promo) => session.Write(session.IsManager, db =>
    {
        Validate.Text(promo.Code, 30);
        Validate.Money(promo.Minimum);
        if (promo.Percent is < 1 or > 100 || promo.From.Date > promo.To.Date)
            throw new InvalidOperationException("Kiểm tra thời hạn và mức giảm từ 1 đến 100%.");
        string code = promo.Code.ToUpperInvariant();
        if (promo.Id == 0)
            db.Execute($"""
                INSERT INTO KhuyenMai(Ma,PhanTram,ToiThieu,TuNgay,DenNgay,KichHoat)
                VALUES({code},{promo.Percent},{promo.Minimum},{promo.From.Date},{promo.To.Date},{promo.Active})
                """);
        else
            db.Execute($"""
                UPDATE KhuyenMai SET Ma={code},PhanTram={promo.Percent},ToiThieu={promo.Minimum},
                    TuNgay={promo.From.Date},DenNgay={promo.To.Date},KichHoat={promo.Active} WHERE Id={promo.Id}
                """);
    });
}
