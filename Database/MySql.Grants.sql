-- Bước 4. Chạy bằng root sau khi nâng cấp V2.
-- Lần đầu, sao chép generated password ở Result Grid vào appsettings.Local.json.
-- Chạy lại chỉ cấp quyền, không đổi mật khẩu tài khoản đã có.
CREATE USER IF NOT EXISTS 'moccafe_app'@'localhost' IDENTIFIED BY RANDOM PASSWORD;
GRANT INSERT, UPDATE ON moccafe.NhanVien TO 'moccafe_app'@'localhost';
GRANT INSERT, UPDATE ON moccafe.CaLam TO 'moccafe_app'@'localhost';
GRANT INSERT, UPDATE ON moccafe.KhachHang TO 'moccafe_app'@'localhost';
GRANT INSERT, UPDATE ON moccafe.KhuyenMai TO 'moccafe_app'@'localhost';
GRANT INSERT, UPDATE ON moccafe.Mon TO 'moccafe_app'@'localhost';
GRANT INSERT, UPDATE ON moccafe.NhaCungCap TO 'moccafe_app'@'localhost';
GRANT INSERT, UPDATE ON moccafe.NguyenLieu TO 'moccafe_app'@'localhost';
GRANT INSERT, UPDATE ON moccafe.Topping TO 'moccafe_app'@'localhost';
GRANT INSERT, UPDATE ON moccafe.Ban TO 'moccafe_app'@'localhost';
GRANT INSERT, UPDATE ON moccafe.DonHang TO 'moccafe_app'@'localhost';
GRANT INSERT ON moccafe.DongMon TO 'moccafe_app'@'localhost';
GRANT INSERT ON moccafe.HoaDon TO 'moccafe_app'@'localhost';
GRANT INSERT ON moccafe.ChiTietThu TO 'moccafe_app'@'localhost';
GRANT INSERT ON moccafe.PhieuKho TO 'moccafe_app'@'localhost';
GRANT INSERT, DELETE ON moccafe.CongThuc TO 'moccafe_app'@'localhost';
GRANT UPDATE (LanGhi) ON moccafe.PhienBan TO 'moccafe_app'@'localhost';
GRANT SELECT ON moccafe.* TO 'moccafe_app'@'localhost';
