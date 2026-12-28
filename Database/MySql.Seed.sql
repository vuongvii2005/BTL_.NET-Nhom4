-- Bước 2. Chỉ chạy trên database mới, chưa có dữ liệu.
USE moccafe;
-- Nhân viên mẫu bị khóa đăng nhập.
START TRANSACTION;

INSERT INTO NhanVien (Id, HoTen, TenDangNhap, VaiTro, BiKhoa)
VALUES (1, 'Quầy mẫu', 'moccafe_demo', 'NhanVien', TRUE);

INSERT INTO CaLam (NhanVienId, TienDau, GhiChu)
SELECT 1, 0, 'Ca mặc định cho bản chưa có đăng nhập' WHERE NOT EXISTS (SELECT 1 FROM CaLam);

INSERT INTO NguyenLieu (Id, Ten, DonVi, Ton, Nguong) VALUES
    (1, 'Cà phê', 'g', 500, 100),
    (2, 'Trà', 'ml', 3000, 500),
    (3, 'Sữa', 'ml', 2000, 300),
    (4, 'Đường', 'g', 1000, 200),
    (5, 'Trân châu', 'g', 300, 90),
    (6, 'Matcha', 'g', 200, 50),
    (7, 'Cốc', 'cái', 100, 20);

-- Giá và công thức nền cho cỡ M. Cỡ L và topping do Core tính.
INSERT INTO Mon (Id, Ten, Nhom, Gia) VALUES
    (1, 'Cà phê sữa đá', 'Cà phê', 25000),
    (2, 'Trà sữa', 'Trà', 30000),
    (3, 'Cà phê đen', 'Cà phê', 20000),
    (4, 'Matcha latte', 'Matcha', 39000),
    (5, 'Bạc xỉu', 'Cà phê', 29000),
    (6, 'Trà tươi', 'Trà', 18000);

INSERT INTO CongThuc (MonId, NguyenLieuId, DinhLuong) VALUES
    (1, 1, 20), (1, 3, 30),
    (2, 2, 150), (2, 3, 50),
    (3, 1, 25),
    (4, 6, 8), (4, 3, 120),
    (5, 1, 15), (5, 3, 60),
    (6, 2, 200);

COMMIT;
