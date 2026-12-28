-- Chỉ xem dữ liệu. Mở trong Workbench bằng Ctrl+Shift+O và chạy toàn bộ.
USE moccafe;
SELECT Id, Ten, Gia, DangBan FROM Mon ORDER BY Id;
SELECT Ten, Ton, DonVi, Nguong FROM NguyenLieu ORDER BY Id;
SELECT d.Id, d.TrangThai, h.GioThu, h.TongTien, h.TienNhan
FROM DonHang d JOIN HoaDon h ON h.DonId=d.Id ORDER BY d.Id DESC LIMIT 100;
SELECT DonId, TenLucBan, CoLy, SoLuong, DonGiaGomPhuPhi FROM DongMon ORDER BY Id DESC LIMIT 100;
SELECT p.HoaDonId, n.Ten, p.BienDong, p.ThoiGian FROM PhieuKho p
JOIN NguyenLieu n ON n.Id=p.NguyenLieuId ORDER BY p.Id DESC LIMIT 100;
SELECT DATE(GioThu) AS Ngay, SUM(TongTien) AS DoanhThu FROM HoaDon GROUP BY DATE(GioThu) ORDER BY Ngay DESC;
