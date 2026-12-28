-- Bước 3. Chạy bằng root sau khi tạo bảng.
-- Lần đầu, sao chép generated password ở Result Grid vào appsettings.Local.json.
-- Chạy lại chỉ cấp quyền, không đổi mật khẩu tài khoản đã có.
CREATE USER IF NOT EXISTS 'moccafe_app'@'localhost' IDENTIFIED BY RANDOM PASSWORD;
GRANT SELECT ON moccafe.* TO 'moccafe_app'@'localhost';
GRANT INSERT, UPDATE (TrangThai) ON moccafe.DonHang TO 'moccafe_app'@'localhost';
GRANT INSERT ON moccafe.DongMon TO 'moccafe_app'@'localhost';
GRANT INSERT ON moccafe.HoaDon TO 'moccafe_app'@'localhost';
GRANT INSERT ON moccafe.PhieuKho TO 'moccafe_app'@'localhost';
GRANT UPDATE (Ton) ON moccafe.NguyenLieu TO 'moccafe_app'@'localhost';
