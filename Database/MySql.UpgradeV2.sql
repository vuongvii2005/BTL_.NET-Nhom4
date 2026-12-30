-- Chạy sau Schema và Seed trên máy mới, hoặc trực tiếp trên v1 đã sao lưu.
-- Đóng các máy bán hàng trước khi chạy. Không nạp lại Seed trên máy có dữ liệu.
USE moccafe;
DROP PROCEDURE IF EXISTS NangCapMocCafeV2;
DELIMITER //
CREATE PROCEDURE NangCapMocCafeV2()
upgrade_db: BEGIN
    DECLARE safe_updates_before BOOLEAN DEFAULT @@SESSION.SQL_SAFE_UPDATES;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        SET SESSION SQL_SAFE_UPDATES=safe_updates_before;
        RESIGNAL;
    END;
    IF EXISTS (SELECT 1 FROM information_schema.TABLES
               WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='PhienBan') THEN
        LEAVE upgrade_db;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM Mon) OR
       (SELECT COUNT(*) FROM NguyenLieu WHERE Ten IN ('Đường','Trân châu','Cốc')) <> 3 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Thiếu dữ liệu v1. Kiểm tra danh mục trước khi nâng cấp.';
    END IF;
    SET SESSION SQL_SAFE_UPDATES=0;
    ALTER TABLE NhanVien MODIFY VaiTro ENUM('QuanLy','NhanVien','PhaChe') NOT NULL,
        ADD Phien INT NOT NULL DEFAULT 1;
    UPDATE CaLam c JOIN NhanVien n ON n.Id=c.NhanVienId
        SET c.Dong=CURRENT_TIMESTAMP WHERE n.TenDangNhap='moccafe_demo' AND c.Dong IS NULL;
    ALTER TABLE KhachHang ADD Diem INT NOT NULL DEFAULT 0 CHECK (Diem>=0);
    CREATE TABLE KhuyenMai (
        Id INT AUTO_INCREMENT PRIMARY KEY, Ma VARCHAR(30) NOT NULL UNIQUE,
        PhanTram INT NOT NULL CHECK (PhanTram BETWEEN 1 AND 100),
        ToiThieu DECIMAL(18,0) NOT NULL CHECK (ToiThieu>=0),
        TuNgay DATE NOT NULL, DenNgay DATE NOT NULL, KichHoat BOOLEAN NOT NULL,
        CHECK (DenNgay>=TuNgay)
    ) ENGINE=InnoDB;
    CREATE TABLE Ban (
        Id INT AUTO_INCREMENT PRIMARY KEY, KhuVuc VARCHAR(50) NOT NULL,
        Ten VARCHAR(50) NOT NULL, UNIQUE(KhuVuc,Ten)
    ) ENGINE=InnoDB;
    INSERT INTO Ban(KhuVuc,Ten) VALUES ('Tầng 1','Bàn 01'),('Tầng 1','Bàn 02'),
        ('Tầng 1','Bàn 03'),('Tầng 1','Bàn 04'),('Tầng 2','Bàn 05'),('Tầng 2','Bàn 06');
    ALTER TABLE NguyenLieu ADD GiaVon DECIMAL(18,4) CHECK (GiaVon>=0),
        ADD LaDuong BOOLEAN NOT NULL DEFAULT FALSE;
    UPDATE NguyenLieu SET LaDuong=TRUE WHERE Ten='Đường';
    CREATE TABLE Topping (
        Id INT AUTO_INCREMENT PRIMARY KEY, Ten VARCHAR(80) NOT NULL UNIQUE,
        Gia DECIMAL(18,0) NOT NULL CHECK (Gia>=0), NguyenLieuId INT NOT NULL,
        DinhLuong INT NOT NULL CHECK (DinhLuong>0), DangBan BOOLEAN NOT NULL,
        FOREIGN KEY (NguyenLieuId) REFERENCES NguyenLieu(Id)
    ) ENGINE=InnoDB;
    INSERT INTO Topping(Ten,Gia,NguyenLieuId,DinhLuong,DangBan)
        SELECT 'Trân châu',5000,Id,30,TRUE FROM NguyenLieu WHERE Ten='Trân châu';
    ALTER TABLE Mon ADD GiaL DECIMAL(18,0) NOT NULL DEFAULT 0 CHECK (GiaL>=0), ADD Anh MEDIUMBLOB;
    UPDATE Mon SET GiaL=Gia+5000;
    ALTER TABLE CongThuc DROP CHECK CongThuc_chk_1,
        ADD DinhLuongL INT NOT NULL DEFAULT 0;
    UPDATE CongThuc SET DinhLuongL=CEIL(DinhLuong*1.25);
    INSERT INTO CongThuc(MonId,NguyenLieuId,DinhLuong,DinhLuongL)
        SELECT m.Id,n.Id,IF(n.LaDuong,20,1),IF(n.LaDuong,30,1)
        FROM Mon m CROSS JOIN NguyenLieu n WHERE n.LaDuong OR n.Ten='Cốc'
        ON DUPLICATE KEY UPDATE DinhLuong=CongThuc.DinhLuong+IF(n.LaDuong,20,1),
                                DinhLuongL=CongThuc.DinhLuongL+IF(n.LaDuong,30,1);
    ALTER TABLE CongThuc ADD CHECK (DinhLuong>=0 AND DinhLuongL>=0 AND DinhLuong+DinhLuongL>0);

    ALTER TABLE DonHang ADD BanId INT, ADD DaThu BOOLEAN NOT NULL DEFAULT FALSE,
        ADD FOREIGN KEY (BanId) REFERENCES Ban(Id), ADD INDEX (DaThu,BanId), ADD INDEX (TrangThai);
    ALTER TABLE DongMon ADD GhiChu VARCHAR(150) NOT NULL DEFAULT '',
        ADD TenTopping VARCHAR(80) NOT NULL DEFAULT '', ADD GiaVon DECIMAL(18,4);
    UPDATE DongMon SET TenTopping='Trân châu' WHERE TranChau=TRUE;
    ALTER TABLE HoaDon ADD YeuCau CHAR(32) UNIQUE, ADD CaId INT, ADD KhachId INT, ADD ViTri VARCHAR(120) NOT NULL DEFAULT 'Tại quầy',
        ADD MaGiam VARCHAR(30) NOT NULL DEFAULT '', ADD GiamGia DECIMAL(18,0) NOT NULL DEFAULT 0,
        ADD DiemDung INT NOT NULL DEFAULT 0, ADD DiemCong INT NOT NULL DEFAULT 0,
        ADD FOREIGN KEY (CaId) REFERENCES CaLam(Id), ADD FOREIGN KEY (KhachId) REFERENCES KhachHang(Id),
        ADD INDEX (GioThu), DROP INDEX DonId, ADD INDEX ix_don (DonId);
    UPDATE HoaDon h JOIN DonHang d ON h.DonId=d.Id SET h.CaId=d.CaId,h.KhachId=d.KhachId,d.DaThu=TRUE;
    ALTER TABLE HoaDon MODIFY CaId INT NOT NULL;
    CREATE TABLE ChiTietThu (
        HoaDonId INT NOT NULL, DongId INT NOT NULL, SoLuong INT NOT NULL CHECK (SoLuong>0),
        PRIMARY KEY (HoaDonId,DongId), FOREIGN KEY (HoaDonId) REFERENCES HoaDon(Id),
        FOREIGN KEY (DongId) REFERENCES DongMon(Id)
    ) ENGINE=InnoDB;
    INSERT INTO ChiTietThu SELECT h.Id,l.Id,l.SoLuong FROM DongMon l JOIN HoaDon h ON h.DonId=l.DonId;
    CREATE TABLE NhaCungCap (
        Id INT AUTO_INCREMENT PRIMARY KEY, Ten VARCHAR(100) NOT NULL UNIQUE,
        DienThoai VARCHAR(20) NOT NULL, KichHoat BOOLEAN NOT NULL
    ) ENGINE=InnoDB;
    ALTER TABLE PhieuKho ADD DonId INT, ADD NhanVienId INT, ADD NhaCungCapId INT,
        ADD FOREIGN KEY (NhaCungCapId) REFERENCES NhaCungCap(Id),
        ADD DonGia DECIMAL(18,4), ADD FOREIGN KEY (DonId) REFERENCES DonHang(Id),
        ADD FOREIGN KEY (NhanVienId) REFERENCES NhanVien(Id), ADD UNIQUE(DonId,NguyenLieuId);
    CREATE TABLE PhienBan (Id INT PRIMARY KEY, LanGhi BIGINT NOT NULL) ENGINE=InnoDB;
    INSERT INTO PhienBan VALUES (2,0);
    SET SESSION SQL_SAFE_UPDATES=safe_updates_before;
END//
DELIMITER ;
CALL NangCapMocCafeV2();
DROP PROCEDURE NangCapMocCafeV2;
