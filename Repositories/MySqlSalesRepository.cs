using MocCafe.Models;
using MySqlConnector;

namespace MocCafe.Repositories;

public sealed class MySqlSalesRepository(string connectionString) : ISalesRepository
{
    public IReadOnlyList<Receipt> GetSales()
    {
        using var db = new MySqlConnection(connectionString);
        db.Open();
        using var command = new MySqlCommand("""
            SELECT d.Id, h.GioThu, h.TienNhan, d.TrangThai, l.TenLucBan, l.CoLy,
                   l.MucDuong, l.Da, l.TranChau, l.SoLuong, l.DonGiaGomPhuPhi
            FROM DonHang d JOIN HoaDon h ON h.DonId=d.Id JOIN DongMon l ON l.DonId=d.Id
            ORDER BY d.Id, l.Id
            """, db);
        using var reader = command.ExecuteReader();
        var rows = new List<(int Id, DateTime Time, decimal Cash, OrderStatus Status, OrderLine Line)>();
        while (reader.Read())
        {
            var price = reader.GetDecimal(10);
            var product = new Product(reader.GetString(4), price, new Dictionary<string, int>());
            var line = new OrderLine(product, reader.GetString(5) == "L", reader.GetInt32(6),
                reader.GetString(7), reader.GetBoolean(8), reader.GetInt32(9)) { PriceAtSale = price };
            rows.Add((reader.GetInt32(0), reader.GetDateTime(1), reader.GetDecimal(2),
                Enum.Parse<OrderStatus>(reader.GetString(3)), line));
        }
        return rows.GroupBy(row => row.Id).Select(group =>
        {
            var first = group.First();
            return new Receipt(first.Id, first.Time, group.Select(row => row.Line).ToList(),
                first.Cash, first.Status);
        }).ToList();
    }

    public Receipt SavePayment(Order order, decimal cash, IReadOnlyList<StockDeduction> deductions)
        => Write((db, tx) =>
        {
            var time = DateTime.Now;
            using var header = new MySqlCommand("""
                INSERT INTO DonHang (CaId, ThoiGian)
                SELECT c.Id, @time FROM CaLam c JOIN NhanVien n ON n.Id=c.NhanVienId
                WHERE c.Dong IS NULL AND n.TenDangNhap='moccafe_demo'
                ORDER BY c.Id DESC LIMIT 1
                """, db, tx);
            header.Parameters.AddWithValue("@time", time);
            if (header.ExecuteNonQuery() != 1)
                throw new InvalidOperationException("Quầy mẫu chưa mở ca.");
            int id = checked((int)header.LastInsertedId);

            foreach (var line in order.Lines)
            {
                using var item = new MySqlCommand("""
                    INSERT INTO DongMon (DonId, MonId, TenLucBan, CoLy, MucDuong, Da, TranChau, SoLuong, DonGiaGomPhuPhi)
                    SELECT @id, Id, Ten, @size, @sugar, @ice, @pearls, @qty, @price
                    FROM Mon WHERE Ten=@name AND Gia=@basePrice AND DangBan=1
                    """, db, tx);
                item.Parameters.AddWithValue("@id", id);
                item.Parameters.AddWithValue("@size", line.Large ? "L" : "M");
                item.Parameters.AddWithValue("@sugar", line.Sugar);
                item.Parameters.AddWithValue("@ice", line.Ice);
                item.Parameters.AddWithValue("@pearls", line.Pearls);
                item.Parameters.AddWithValue("@qty", line.Quantity);
                item.Parameters.AddWithValue("@price", line.UnitPrice);
                item.Parameters.AddWithValue("@name", line.Name);
                item.Parameters.AddWithValue("@basePrice", line.Product.Price);
                if (item.ExecuteNonQuery() != 1)
                    throw new InvalidOperationException("Menu đã thay đổi. Hãy mở lại ứng dụng.");
            }

            using var bill = new MySqlCommand("""
                INSERT INTO HoaDon (DonId, GioThu, TongTien, TienNhan, PhuongThuc)
                VALUES (@id, @time, @total, @cash, 'Cash')
                """, db, tx);
            bill.Parameters.AddWithValue("@id", id);
            bill.Parameters.AddWithValue("@time", time);
            bill.Parameters.AddWithValue("@total", order.Total);
            bill.Parameters.AddWithValue("@cash", cash);
            bill.ExecuteNonQuery();

            foreach (var deduction in deductions)
            {
                using var stock = new MySqlCommand("""
                    UPDATE NguyenLieu SET Ton=Ton-@amount
                    WHERE Ten=@name AND Ton=@before AND Ton>=@amount
                    """, db, tx);
                stock.Parameters.AddWithValue("@amount", deduction.Amount);
                stock.Parameters.AddWithValue("@name", deduction.Ingredient);
                stock.Parameters.AddWithValue("@before", deduction.Before);
                if (stock.ExecuteNonQuery() != 1)
                    throw new InvalidOperationException("Tồn kho đã thay đổi. Hãy mở lại ứng dụng.");

                using var movement = new MySqlCommand("""
                    INSERT INTO PhieuKho (NguyenLieuId, HoaDonId, BienDong, LyDo)
                    SELECT Id, @bill, @delta, 'Bán hàng' FROM NguyenLieu WHERE Ten=@name
                    """, db, tx);
                movement.Parameters.AddWithValue("@bill", bill.LastInsertedId);
                movement.Parameters.AddWithValue("@delta", -deduction.Amount);
                movement.Parameters.AddWithValue("@name", deduction.Ingredient);
                movement.ExecuteNonQuery();
            }
            return new Receipt(id, time, order.Lines, cash);
        });

    public void UpdateStatus(int orderId, OrderStatus current, OrderStatus next)
        => Write((db, tx) =>
        {
            using var command = new MySqlCommand(
                "UPDATE DonHang SET TrangThai=@next WHERE Id=@id AND TrangThai=@current", db, tx);
            command.Parameters.AddWithValue("@next", next.ToString());
            command.Parameters.AddWithValue("@current", current.ToString());
            command.Parameters.AddWithValue("@id", orderId);
            if (command.ExecuteNonQuery() != 1)
                throw new InvalidOperationException("Đơn đã thay đổi. Hãy mở lại ứng dụng.");
            return next;
        });

    private T Write<T>(Func<MySqlConnection, MySqlTransaction, T> action)
    {
        try
        {
            using var db = new MySqlConnection(connectionString);
            db.Open();
            using var tx = db.BeginTransaction();
            var result = action(db, tx);
            tx.Commit();
            return result;
        }
        catch (MySqlException ex)
        {
            throw new InvalidOperationException(ex.Number is 1142 or 1143
                ? "Thiếu quyền ghi. Chạy MySql.Grants.sql bằng tài khoản quản trị."
                : $"Lỗi MySQL {ex.Number}. Kiểm tra hóa đơn trong Workbench trước khi thử lại.", ex);
        }
    }
}
