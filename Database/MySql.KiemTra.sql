-- Chỉ đọc. Dùng sau khi nâng cấp lên V2.
USE moccafe;
SELECT Id AS PhienBan, LanGhi FROM PhienBan;
SELECT Id, HoTen, VaiTro, BiKhoa FROM NhanVien;
SELECT Id, Ten, Nhom, Gia, GiaL, DangBan FROM Mon ORDER BY Id;
SELECT Ten, Ton, DonVi, Nguong, GiaVon FROM NguyenLieu ORDER BY Id;

-- Một hóa đơn có thể thu nhiều lượt gọi món. Một dòng món có thể chia cho nhiều hóa đơn.
SELECT h.Id AS HoaDon, h.CaId, h.ViTri, h.GioThu, h.PhuongThuc, h.TongTien, h.TienNhan,
       h.GiamGia, h.DiemDung, h.DiemCong
FROM HoaDon h ORDER BY h.Id DESC LIMIT 100;
SELECT t.HoaDonId, l.DonId, l.TenLucBan, l.CoLy, t.SoLuong, l.DonGiaGomPhuPhi, l.TenTopping, l.GhiChu
FROM ChiTietThu t JOIN DongMon l ON l.Id=t.DongId ORDER BY t.HoaDonId DESC LIMIT 100;
SELECT d.Id, b.KhuVuc, b.Ten, d.TrangThai, d.DaThu FROM DonHang d LEFT JOIN Ban b ON b.Id=d.BanId
WHERE d.DaThu=0 OR d.TrangThai<>'Delivered' ORDER BY d.Id;
SELECT p.HoaDonId, p.DonId, n.Ten, p.BienDong, p.ThoiGian, p.LyDo, s.Ten AS NhaCungCap
FROM PhieuKho p JOIN NguyenLieu n ON n.Id=p.NguyenLieuId
LEFT JOIN NhaCungCap s ON s.Id=p.NhaCungCapId ORDER BY p.Id DESC LIMIT 100;
SELECT DATE(GioThu) AS Ngay, SUM(TongTien) AS DoanhThu FROM HoaDon GROUP BY DATE(GioThu) ORDER BY Ngay DESC;

-- Hai truy vấn sau trả về 0 dòng khi hóa đơn và số ly khớp.
SELECT h.Id FROM HoaDon h LEFT JOIN ChiTietThu t ON t.HoaDonId=h.Id
LEFT JOIN DongMon l ON l.Id=t.DongId GROUP BY h.Id,h.TongTien,h.GiamGia,h.DiemDung
HAVING COUNT(l.Id)=0 OR SUM(t.SoLuong*l.DonGiaGomPhuPhi)<>h.TongTien+h.GiamGia+h.DiemDung*1000;
SELECT l.Id FROM DongMon l JOIN DonHang d ON d.Id=l.DonId LEFT JOIN ChiTietThu t ON t.DongId=l.Id
GROUP BY l.Id,l.SoLuong,d.DaThu HAVING SUM(t.SoLuong)>l.SoLuong OR (d.DaThu AND COALESCE(SUM(t.SoLuong),0)<>l.SoLuong);
