using System.Data.Common;
using MocCafe.Models;
using MocCafe.Services;

namespace MocCafe.Repositories;

public sealed class SalesRepository(Session session) : ISalesRepository
{
    public List<CafeTable> Tables() => session.Read(session.CanSell, db => db.List(
        $"SELECT Id,KhuVuc,Ten FROM Ban ORDER BY KhuVuc,Ten",
        r => new CafeTable(r.GetInt32(0), r.GetString(1), r.GetString(2))));

    public void SaveTable(int id, string area, string name) => session.Write(session.IsManager, db =>
    {
        Validate.Text(area, 50);
        Validate.Text(name, 50);
        if (id == 0)
            db.Execute($"INSERT INTO Ban(KhuVuc,Ten) VALUES({area},{name})");
        else
            db.Execute($"UPDATE Ban SET KhuVuc={area},Ten={name} WHERE Id={id}");
    });

    private static CafeTable GetTable(Sql db, int id) => db.List(
        $"SELECT KhuVuc,Ten FROM Ban WHERE Id={id}", r => new CafeTable(id, r.GetString(0), r.GetString(1)))
        .SingleOrDefault() ?? throw new InvalidOperationException("Vui lòng chọn bàn.");

    public List<(int TableId, SoldLine Line)> OpenLines() => session.Read(session.CanSell, db => OpenLines(db, null));

    // Số ly chưa thanh toán = số ly đã gọi - số ly đã thu trong ChiTietThu.
    private static List<(int TableId, SoldLine Line)> OpenLines(Sql db, int? tableId) => db.List($"""
        SELECT l.Id,l.DonId,l.TenLucBan,l.CoLy,l.MucDuong,l.Da,l.TenTopping,l.GhiChu,
            (l.SoLuong-COALESCE((SELECT SUM(t.SoLuong) FROM ChiTietThu t WHERE t.DongId=l.Id),0)),
            l.DonGiaGomPhuPhi,l.GiaVon,d.BanId,l.SoLuong
        FROM DonHang d JOIN DongMon l ON l.DonId=d.Id
        WHERE d.DaThu=0 AND d.BanId IS NOT NULL AND ({tableId} IS NULL OR d.BanId={tableId})
        ORDER BY l.Id
        """, r => (TableId: r.GetInt32(11), Line: Line(r, false) with
        {
            PaidBefore = r.GetInt32(12) - r.GetInt32(8)
        })).Where(x => x.Line.Quantity > 0).ToList();

    private static SoldLine Line(DbDataReader r, bool cost) => new(r.GetInt32(0), r.GetInt32(1), r.GetString(2),
        OrderLine.Detail(r.GetString(3), r.GetInt32(4), r.GetString(5), r.GetString(6), r.GetString(7)),
        r.GetInt32(8), r.GetDecimal(9), !cost || r.IsDBNull(10) ? null : r.GetDecimal(10));

    public void Move(int from, int to, IReadOnlyList<SoldLine> expected) => session.Write(session.CanSell, db =>
    {
        session.RequireShift(db);
        GetTable(db, to);
        if (from == to || expected.Count == 0 ||
            !OpenLines(db, from).Select(x => x.Line).SequenceEqual(expected))
            throw new InvalidOperationException("Kiểm tra bàn nguồn và tải lại danh sách món.");
        db.Execute($"UPDATE DonHang SET BanId={to} WHERE BanId={from} AND DaThu=0");
    });

    public List<Ticket> Pending() => session.Read(session.CanMake || session.CanSell, db =>
    {
        var rows = db.List($"""
            SELECT l.Id,l.DonId,l.TenLucBan,l.CoLy,l.MucDuong,l.Da,l.TenTopping,l.GhiChu,
                l.SoLuong,l.DonGiaGomPhuPhi,l.GiaVon,d.ThoiGian,d.TrangThai,b.KhuVuc,b.Ten
            FROM DonHang d JOIN DongMon l ON l.DonId=d.Id LEFT JOIN Ban b ON b.Id=d.BanId
            WHERE d.TrangThai<>'Delivered' ORDER BY d.Id,l.Id
            """, r => (Item: Line(r, false), Time: r.GetDateTime(11), Status: Enum.Parse<OrderStatus>(r.GetString(12)),
                Location: r.IsDBNull(13) ? "Mang đi" : $"{r.GetString(13)} · {r.GetString(14)}"));
        return rows.GroupBy(x => x.Item.TicketId).Select(group =>
        {
            var first = group.First();
            return new Ticket(group.Key, first.Time, first.Location, first.Status, group.Select(x => x.Item).ToList());
        }).ToList();
    });

    public void Advance(Ticket ticket) => session.Write(session.CanMake, db =>
    {
        // Chỉ chuyển bước nếu trạng thái trong database vẫn giống trên màn hình.
        if (ticket.Status >= OrderStatus.Delivered || db.Execute($"""
            UPDATE DonHang SET TrangThai={(ticket.Status + 1).ToString()}
            WHERE Id={ticket.Id} AND TrangThai={ticket.Status.ToString()}
            """) != 1) throw new InvalidOperationException("Trạng thái đơn đã thay đổi. Vui lòng tải lại.");
    });

    public void Send(int tableId, IReadOnlyList<OrderLine> lines) => session.Write(session.CanSell, db =>
    {
        int shift = session.RequireShift(db);
        GetTable(db, tableId);
        CreateTicket(db, shift, tableId, lines);
    });

    private List<SoldLine> CreateTicket(Sql db, int shift, int? table, IReadOnlyList<OrderLine> lines)
    {
        if (lines.Count == 0) throw new InvalidOperationException("Đơn chưa có món.");
        var inventory = new InventoryService(CatalogRepository.Load(db, true));
        var requirements = inventory.CalculateRequirements(lines);
        var time = DateTime.Now;
        int ticket = db.Insert($"INSERT INTO DonHang(CaId,BanId,ThoiGian) VALUES({shift},{table},{time})");
        var saved = new List<SoldLine>();
        foreach (var line in lines)
        {
            // Lưu giá lúc bán để sau này đổi giá món thì hóa đơn cũ vẫn đúng.
            decimal? cost = inventory.Cost(line);
            int id = db.Insert($"""
                INSERT INTO DongMon(DonId,MonId,TenLucBan,CoLy,MucDuong,Da,TranChau,SoLuong,
                    DonGiaGomPhuPhi,GhiChu,TenTopping,GiaVon)
                VALUES({ticket},{line.Product.Id},{line.Product.Name},{(line.Large ? "L" : "M")},{line.Sugar},{line.Ice},
                    {line.Topping?.Name == "Trân châu"},{line.Quantity},{line.UnitPrice},{line.Note},{line.Topping?.Name ?? ""},{cost})
                """);
            saved.Add(new SoldLine(id, ticket, line.Product.Name, line.Options, line.Quantity, line.UnitPrice, cost));
        }
        foreach (var (id, amount) in requirements)
        {
            if (db.Execute($"UPDATE NguyenLieu SET Ton=Ton-{amount} WHERE Id={id} AND Ton>={amount}") != 1)
                throw new InvalidOperationException("Tồn kho thay đổi. Vui lòng tải lại.");
            db.Execute($"""
                INSERT INTO PhieuKho(NguyenLieuId,DonId,NhanVienId,BienDong,ThoiGian,LyDo)
                VALUES({id},{ticket},{session.User.Id},{-amount},{time},'Bán hàng')
                """);
        }
        return saved;
    }

    public int Pay(Checkout checkout)
    {
        int receipt = 0;
        session.Write(session.CanSell, db =>
        {
            // Cùng một RequestId thì chỉ thu một lần, kể cả khi bấm lại.
            if (db.Count($"SELECT COUNT(*) FROM HoaDon WHERE YeuCau={checkout.RequestId}") > 0)
                throw new InvalidOperationException("Yêu cầu này đã thanh toán. Hãy xem lại hóa đơn.");
            int shift = session.RequireShift(db);
            int? table = checkout.TableId == 0 ? null : checkout.TableId;
            string location = table.HasValue ? GetTable(db, table.Value).ToString() : "Mang đi";
            var lines = new List<SoldLine>();
            if (checkout.Served.Count > 0)
            {
                if (!table.HasValue) throw new InvalidOperationException("Chọn bàn cần thanh toán.");
                // Đọc lại số ly còn trên bàn phòng khi quầy khác vừa tách hóa đơn.
                var outstanding = OpenLines(db, table).ToDictionary(x => x.Line.Id, x => x.Line);
                foreach (var requested in checkout.Served)
                {
                    if (!outstanding.Remove(requested.Id, out var line) ||
                        line.PaidBefore != requested.PaidBefore || requested.Quantity < 1 || requested.Quantity > line.Quantity)
                        throw new InvalidOperationException("Món đã được thu hoặc chuyển bàn. Vui lòng tải lại.");
                    lines.Add(line with { Quantity = requested.Quantity });
                }
            }
            // Chỉ món mới cần tạo phiếu. Món đã gửi pha chế thì đã trừ kho rồi.
            if (checkout.NewLines.Count > 0)
                lines.AddRange(CreateTicket(db, shift, table, checkout.NewLines));
            if (lines.Count == 0) throw new InvalidOperationException("Chưa chọn món thanh toán.");

            var customer = checkout.Customer == null ? null : CustomerRepository.Customers(db, checkout.Customer.Id).Single();
            var promo = checkout.Promotion == null ? null : CustomerRepository.Promotions(db, checkout.Promotion.Id).Single();
            var quote = Payment.Quote(lines.Sum(l => l.Amount), promo, customer, checkout.Points);
            if (promo != checkout.Promotion || quote.Total != checkout.ExpectedTotal || customer != checkout.Customer)
                throw new InvalidOperationException("Dữ liệu thanh toán thay đổi. Tải lại trước khi thu tiền.");
            Validate.Money(checkout.Received);
            if (!Enum.IsDefined(checkout.Method) || checkout.Received < quote.Total ||
                (checkout.Method == PaymentMethod.Transfer && checkout.Received != quote.Total))
                throw new InvalidOperationException("Kiểm tra phương thức và tiền khách đưa.");

            receipt = db.Insert($"""
                INSERT INTO HoaDon(YeuCau,DonId,CaId,KhachId,ViTri,GioThu,TongTien,TienNhan,PhuongThuc,MaGiam,GiamGia,DiemDung,DiemCong)
                VALUES({checkout.RequestId},{lines[0].TicketId},{shift},{customer?.Id},{location},{DateTime.Now},{quote.Total},{checkout.Received},
                    {checkout.Method.ToString()},{promo?.Code ?? ""},{quote.Discount},{quote.PointsUsed},{quote.PointsEarned})
                """);
            foreach (var line in lines)
                db.Execute($"INSERT INTO ChiTietThu(HoaDonId,DongId,SoLuong) VALUES({receipt},{line.Id},{line.Quantity})");
            // Nếu còn dù chỉ một ly chưa thu tiền thì vẫn để đơn mở.
            foreach (int id in lines.Select(l => l.TicketId).Distinct())
                db.Execute($"""
                    UPDATE DonHang SET DaThu=1 WHERE Id={id} AND NOT EXISTS (
                        SELECT 1 FROM DongMon l WHERE l.DonId={id} AND l.SoLuong>
                            COALESCE((SELECT SUM(t.SoLuong) FROM ChiTietThu t WHERE t.DongId=l.Id),0))
                    """);
            if (customer != null)
                db.Execute($"UPDATE KhachHang SET Diem=Diem+{quote.PointsEarned}-{quote.PointsUsed} WHERE Id={customer.Id}");
        });
        return receipt;
    }

    // Tab Hóa đơn và Tổng quan dùng chung truy vấn này. Thu ngân chỉ thấy ca đang mở của mình.
    public List<Receipt> Sales(DateTime from, DateTime to, int? shiftId = null) => session.Read(session.CanSell, db =>
    {
        if (to < from) throw new InvalidOperationException("Ngày kết thúc phải sau hoặc bằng ngày bắt đầu.");
        var rows = db.List($"""
            SELECT l.Id,l.DonId,l.TenLucBan,l.CoLy,l.MucDuong,l.Da,l.TenTopping,l.GhiChu,t.SoLuong,
                l.DonGiaGomPhuPhi,l.GiaVon,h.Id,h.GioThu,h.CaId,n.HoTen,h.ViTri,COALESCE(k.HoTen,'Khách lẻ'),
                h.PhuongThuc,h.TongTien,h.TienNhan,h.MaGiam,h.GiamGia,h.DiemDung,h.DiemCong,n.Id
            FROM HoaDon h JOIN ChiTietThu t ON t.HoaDonId=h.Id JOIN DongMon l ON t.DongId=l.Id
            JOIN CaLam c ON c.Id=h.CaId JOIN NhanVien n ON n.Id=c.NhanVienId LEFT JOIN KhachHang k ON k.Id=h.KhachId
            WHERE h.GioThu>={from.Date} AND h.GioThu<{to.Date.AddDays(1)}
                AND ({shiftId} IS NULL OR h.CaId={shiftId})
                AND ({session.IsManager} OR (n.Id={session.User.Id} AND c.Dong IS NULL))
            ORDER BY h.Id DESC,l.Id
            """, r => (Item: Line(r, session.IsManager),
                Bill: new Receipt(r.GetInt32(11),r.GetDateTime(12),r.GetInt32(13),r.GetInt32(24),r.GetString(14),r.GetString(15),
                    r.GetString(16),Enum.Parse<PaymentMethod>(r.GetString(17)),r.GetDecimal(18),r.GetDecimal(19),
                    r.GetString(20),r.GetDecimal(21),r.GetInt32(22),r.GetInt32(23),[])));
        return rows.GroupBy(x => x.Bill.Id)
            .Select(group => group.First().Bill with { Lines = group.Select(x => x.Item).ToList() }).ToList();
    });
}
