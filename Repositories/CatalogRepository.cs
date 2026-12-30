using MocCafe.Models;
using MocCafe.Services;

namespace MocCafe.Repositories;

public sealed class CatalogRepository(Session session) : ICatalogRepository
{
    // Thu ngân cần số lượng tồn để bán hàng, chỉ quản lý mới xem được giá vốn.
    public Catalog GetCatalog() => session.Read(session.CanSell, db => Load(db, session.IsManager));

    private static List<Ingredient> Ingredients(Sql db, bool includeCost)
        => db.List($"SELECT Id,Ten,DonVi,Ton,Nguong,GiaVon,LaDuong FROM NguyenLieu ORDER BY Id",
            r => new Ingredient(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetInt32(3), r.GetInt32(4),
                !includeCost || r.IsDBNull(5) ? null : r.GetDecimal(5), r.GetBoolean(6)));

    internal static Catalog Load(Sql db, bool includeCost)
    {
        var ingredients = Ingredients(db, includeCost);
        // Gom các dòng công thức theo mã món để gắn vào từng Product bên dưới.
        var recipes = db.List($"SELECT MonId,NguyenLieuId,DinhLuong,DinhLuongL FROM CongThuc ORDER BY NguyenLieuId",
            r => (Product: r.GetInt32(0), Part: new Portion(r.GetInt32(1), r.GetInt32(2), r.GetInt32(3))))
            .ToLookup(p => p.Product, p => p.Part);
        var products = db.List($"SELECT Id,Ten,Nhom,Gia,GiaL,DangBan,Anh FROM Mon ORDER BY Id",
            r => new Product(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetDecimal(3), r.GetDecimal(4),
                r.GetBoolean(5), recipes[r.GetInt32(0)].ToArray(), r.IsDBNull(6) ? null : (byte[])r.GetValue(6)));
        var extras = db.List($"SELECT Id,Ten,Gia,NguyenLieuId,DinhLuong,DangBan FROM Topping ORDER BY Ten",
            r => new Topping(r.GetInt32(0), r.GetString(1), r.GetDecimal(2), r.GetInt32(3), r.GetInt32(4), r.GetBoolean(5)));
        return new Catalog(ingredients, products, extras);
    }

    public void SaveProduct(Product product) => session.Write(session.IsManager, db =>
    {
        Validate.Text(product.Name, 100);
        Validate.Text(product.Group, 50);
        Validate.Money(product.Price);
        Validate.Money(product.LargePrice);
        var parts = product.Recipe;
        var ingredients = db.List($"SELECT Id FROM NguyenLieu WHERE LaDuong=0", r => r.GetInt32(0));
        if (!parts.Any(p => p.Medium > 0 && ingredients.Contains(p.IngredientId)) ||
            !parts.Any(p => p.Large > 0 && ingredients.Contains(p.IngredientId)) ||
            parts.Any(p => p.Medium is < 0 or > 1_000_000 || p.Large is < 0 or > 1_000_000) ||
            parts.DistinctBy(p => p.IngredientId).Count() != parts.Count)
            throw new InvalidOperationException("Cần công thức hợp lệ cho cả hai cỡ ly.");
        int id = product.Id;
        if (id == 0)
            id = db.Insert($"""
                INSERT INTO Mon(Ten,Nhom,Gia,GiaL,DangBan,Anh)
                VALUES({product.Name},{product.Group},{product.Price},{product.LargePrice},{product.Active},{product.Image})
                """);
        else
        {
            db.Execute($"""
                UPDATE Mon SET Ten={product.Name},Nhom={product.Group},Gia={product.Price},GiaL={product.LargePrice},
                    DangBan={product.Active},Anh={product.Image} WHERE Id={id}
                """);
            db.Execute($"DELETE FROM CongThuc WHERE MonId={id}");
        }
        foreach (var part in parts.Where(p => p.Medium + p.Large > 0))
            db.Execute($"""
                INSERT INTO CongThuc(MonId,NguyenLieuId,DinhLuong,DinhLuongL)
                VALUES({id},{part.IngredientId},{part.Medium},{part.Large})
                """);
    });

    public void SaveIngredient(Ingredient item) => session.Write(session.IsManager, db =>
    {
        Validate.Text(item.Name, 100);
        Validate.Text(item.Unit, 10);
        if (item.WarningLevel < 0 || item.Cost is < 0 or > 999_999_999)
            throw new InvalidOperationException("Kiểm tra giá vốn và ngưỡng tồn.");
        if (item.Id == 0)
            db.Execute($"""
                INSERT INTO NguyenLieu(Ten,DonVi,Ton,Nguong,GiaVon,LaDuong)
                VALUES({item.Name},{item.Unit},0,{item.WarningLevel},{item.Cost},{item.IsSugar})
                """);
        else if (db.Execute($"""
            UPDATE NguyenLieu SET Ten={item.Name},Nguong={item.WarningLevel},GiaVon={item.Cost},LaDuong={item.IsSugar}
            WHERE Id={item.Id} AND Ton={item.Stock}
            """) != 1) throw new InvalidOperationException("Tồn kho đã thay đổi. Vui lòng tải lại.");
    });

    public void SaveTopping(Topping item) => session.Write(session.IsManager, db =>
    {
        Validate.Text(item.Name, 80);
        Validate.Money(item.Price);
        if (item.Amount is < 1 or > 1_000_000)
            throw new InvalidOperationException("Định lượng topping không hợp lệ.");
        if (item.Id == 0)
            db.Execute($"""
                INSERT INTO Topping(Ten,Gia,NguyenLieuId,DinhLuong,DangBan)
                VALUES({item.Name},{item.Price},{item.IngredientId},{item.Amount},{item.Active})
                """);
        else
            db.Execute($"""
                UPDATE Topping SET Ten={item.Name},Gia={item.Price},NguyenLieuId={item.IngredientId},
                    DinhLuong={item.Amount},DangBan={item.Active} WHERE Id={item.Id}
                """);
    });

    public List<Supplier> Suppliers() => session.Read(session.IsManager, db => db.List(
        $"SELECT Id,Ten,DienThoai,KichHoat FROM NhaCungCap ORDER BY Ten",
        r => new Supplier(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetBoolean(3))));

    public void SaveSupplier(Supplier supplier) => session.Write(session.IsManager, db =>
    {
        Validate.Text(supplier.Name, 100);
        if (supplier.Phone.Length > 20 || !supplier.Phone.All(char.IsAsciiDigit))
            throw new InvalidOperationException("Kiểm tra số điện thoại nhà cung cấp.");
        if (supplier.Id == 0)
            db.Execute($"""
                INSERT INTO NhaCungCap(Ten,DienThoai,KichHoat)
                VALUES({supplier.Name},{supplier.Phone},{supplier.Active})
                """);
        else
            db.Execute($"""
                UPDATE NhaCungCap SET Ten={supplier.Name},DienThoai={supplier.Phone},KichHoat={supplier.Active}
                WHERE Id={supplier.Id}
                """);
    });

    public void AdjustStock(int ingredientId, MovementType type, int quantity, decimal price,
        int? supplierId, string note, int before) => session.Write(session.IsManager, db =>
    {
        if (quantity < 0 || note.Length > 110 || price is < 0 or > 999_999_999)
            throw new InvalidOperationException("Kiểm tra số lượng, đơn giá và ghi chú.");
        var item = Ingredients(db, true).SingleOrDefault(i => i.Id == ingredientId)
            ?? throw new InvalidOperationException("Không tìm thấy nguyên liệu.");
        // Nếu có người vừa bán hoặc nhập thêm hàng thì phải kiểm tra lại số tồn trước khi lưu.
        if (item.Stock != before) throw new InvalidOperationException("Tồn kho đã thay đổi. Hãy tải lại.");
        int delta = type switch
        {
            MovementType.Receive => quantity,
            MovementType.Waste => -quantity,
            // Ví dụ sổ ghi 10, đếm được 8 thì phiếu kiểm kho ghi -2.
            MovementType.Count => quantity - item.Stock,
            _ => throw new InvalidOperationException("Loại phiếu không hợp lệ.")
        };
        if (delta == 0 || (long)item.Stock + delta is < 0 or > int.MaxValue)
            throw new InvalidOperationException("Không phát sinh thay đổi hoặc tồn kho không hợp lệ.");
        var cost = item.Cost;
        if (type == MovementType.Receive)
        {
            if (db.Count($"SELECT COUNT(*) FROM NhaCungCap WHERE Id={supplierId} AND KichHoat=1") != 1)
                throw new InvalidOperationException("Chọn nhà cung cấp đang giao dịch.");
            if (item.Stock > 0 && item.Cost == null)
                throw new InvalidOperationException("Cần nhập giá vốn tồn đầu trước khi tính bình quân.");
            // Giá vốn mới bằng tổng tiền hàng cũ và hàng mới chia cho tổng số lượng.
            cost = decimal.Round((item.Stock * (cost ?? 0) + quantity * price) / (item.Stock + delta), 4);
        }
        string reason = type == MovementType.Receive ? "Nhập hàng" : type == MovementType.Count ? "Kiểm kho" : "Xuất hủy";
        if (note.Length > 0) reason += " · " + note;
        // Cập nhật tồn kho và lưu một dòng vào PhieuKho để xem lại ở Thẻ kho.
        db.Execute($"UPDATE NguyenLieu SET Ton=Ton+{delta},GiaVon={cost} WHERE Id={item.Id}");
        db.Execute($"""
            INSERT INTO PhieuKho(NguyenLieuId,NhanVienId,BienDong,ThoiGian,LyDo,NhaCungCapId,DonGia)
            VALUES({item.Id},{session.User.Id},{delta},{DateTime.Now},{reason},{supplierId},{(type == MovementType.Receive ? price : (decimal?)null)})
            """);
    });

    public List<StockMovement> Movements(int ingredientId) => session.Read(session.IsManager, db => db.List($"""
        SELECT p.ThoiGian,n.Ten,p.BienDong,n.DonVi,p.LyDo,COALESCE(s.Ten,''),p.DonGia,
            COALESCE(v.HoTen,''),p.DonId
        FROM PhieuKho p JOIN NguyenLieu n ON n.Id=p.NguyenLieuId LEFT JOIN NhanVien v ON v.Id=p.NhanVienId
        LEFT JOIN NhaCungCap s ON s.Id=p.NhaCungCapId
        WHERE p.NguyenLieuId={ingredientId} ORDER BY p.Id DESC
        """, r => new StockMovement(r.GetDateTime(0), r.GetString(1), r.GetInt32(2), r.GetString(3), r.GetString(4),
            r.GetString(5), r.IsDBNull(6) ? null : r.GetDecimal(6), r.GetString(7), r.IsDBNull(8) ? null : r.GetInt32(8))));
}
