-- SQL Server. Chạy một lần trên database thử nghiệm trống đã chọn trong SSMS.
-- Không xóa bảng cũ. Dừng nếu cấu trúc đã có.
SET XACT_ABORT ON;
BEGIN TRANSACTION;
CREATE TABLE dbo.NhanVien(
 Id int IDENTITY PRIMARY KEY, HoTen nvarchar(100) NOT NULL,
 TenDangNhap nvarchar(50) UNIQUE NOT NULL, MatKhauBam nvarchar(512) NOT NULL,
 VaiTro varchar(10) NOT NULL CHECK(VaiTro IN ('QuanLy','NhanVien')),
 BiKhoa bit NOT NULL DEFAULT 0);
CREATE TABLE dbo.CaLam(
 Id int IDENTITY PRIMARY KEY, NhanVienId int NOT NULL REFERENCES dbo.NhanVien(Id),
 Mo datetime2 NOT NULL DEFAULT SYSDATETIME(), Dong datetime2,
 TienDau decimal(18,0) NOT NULL CHECK(TienDau>=0), TienDem decimal(18,0), GhiChu nvarchar(255));
CREATE TABLE dbo.KhachHang(
 Id int IDENTITY PRIMARY KEY, HoTen nvarchar(100) NOT NULL, DienThoai varchar(20) NOT NULL UNIQUE);
CREATE TABLE dbo.Mon(
 Id int IDENTITY PRIMARY KEY, Ten nvarchar(100) NOT NULL, Nhom nvarchar(50) NOT NULL,
 CoLy varchar(10) NOT NULL, Gia decimal(18,0) NOT NULL CHECK(Gia>=0), DangBan bit NOT NULL DEFAULT 1,
 UNIQUE(Ten,CoLy));
CREATE TABLE dbo.NguyenLieu(
 Id int IDENTITY PRIMARY KEY, Ten nvarchar(100) UNIQUE NOT NULL, DonVi nvarchar(10) NOT NULL,
 Ton int NOT NULL CHECK(Ton>=0), Nguong int NOT NULL CHECK(Nguong>=0));
CREATE TABLE dbo.CongThuc(
 MonId int REFERENCES dbo.Mon(Id), NguyenLieuId int REFERENCES dbo.NguyenLieu(Id),
 DinhLuong int NOT NULL CHECK(DinhLuong>0), PRIMARY KEY(MonId,NguyenLieuId));
CREATE TABLE dbo.DonHang(
 Id int IDENTITY PRIMARY KEY, CaId int NOT NULL REFERENCES dbo.CaLam(Id),
 KhachId int NULL REFERENCES dbo.KhachHang(Id), ThoiGian datetime2 NOT NULL DEFAULT SYSDATETIME(),
 TrangThai varchar(16) NOT NULL CHECK(TrangThai IN ('Draft','Waiting','Making','Ready','Delivered','Cancelled')));
CREATE TABLE dbo.DongMon(
 Id int IDENTITY PRIMARY KEY, DonId int NOT NULL REFERENCES dbo.DonHang(Id),
 MonId int NOT NULL REFERENCES dbo.Mon(Id), TenLucBan nvarchar(120) NOT NULL,
 TuyChon nvarchar(200), SoLuong int NOT NULL CHECK(SoLuong>0),
 DonGiaGomPhuPhi decimal(18,0) NOT NULL CHECK(DonGiaGomPhuPhi>=0));
CREATE TABLE dbo.HoaDon(
 Id int IDENTITY PRIMARY KEY, DonId int NOT NULL UNIQUE REFERENCES dbo.DonHang(Id),
 GioThu datetime2 NOT NULL DEFAULT SYSDATETIME(), TongTien decimal(18,0) NOT NULL CHECK(TongTien>=0),
 TienNhan decimal(18,0) NOT NULL, CHECK(TienNhan>=TongTien),
 PhuongThuc varchar(12) NOT NULL CHECK(PhuongThuc IN ('Cash','Transfer')));
CREATE TABLE dbo.PhieuKho(
 Id int IDENTITY PRIMARY KEY, NguyenLieuId int NOT NULL REFERENCES dbo.NguyenLieu(Id),
 HoaDonId int NULL REFERENCES dbo.HoaDon(Id), BienDong int NOT NULL CHECK(BienDong<>0),
 ThoiGian datetime2 NOT NULL DEFAULT SYSDATETIME(), LyDo nvarchar(150) NOT NULL);
COMMIT;
