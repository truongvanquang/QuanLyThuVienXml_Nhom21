/* ============================================================================
   ĐỒ ÁN MÔN HỌC: CÔNG NGHỆ XML (Lớp 126CNX01 — Nhóm STT 21)
   TRƯỜNG ĐẠI HỌC SƯ PHẠM KỸ THUẬT — ĐẠI HỌC ĐÀ NẴNG
   ĐỀ TÀI: XÂY DỰNG HỆ THỐNG QUẢN LÝ THƯ VIỆN VÀ BÁN SÁCH TRỰC TUYẾN
   CƠ SỞ DỮ LIỆU: dbQuanLyThuVien (7 bảng chuẩn 3NF + Stored Procedure OPENXML)
   ============================================================================ */

IF DB_ID(N'dbQuanLyThuVien') IS NULL
BEGIN
    CREATE DATABASE dbQuanLyThuVien;
END
GO

USE dbQuanLyThuVien;
GO

-- Xóa các đối tượng cũ nếu tồn tại (theo đúng thứ tự khóa ngoại)
IF OBJECT_ID(N'dbo.sp_DongBoSachTuXml', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_DongBoSachTuXml;
IF OBJECT_ID(N'dbo.tbChiTietHoaDon', N'U') IS NOT NULL DROP TABLE dbo.tbChiTietHoaDon;
IF OBJECT_ID(N'dbo.tbHoaDonBanSach', N'U') IS NOT NULL DROP TABLE dbo.tbHoaDonBanSach;
IF OBJECT_ID(N'dbo.tbChiTietMuon', N'U') IS NOT NULL DROP TABLE dbo.tbChiTietMuon;
IF OBJECT_ID(N'dbo.tbPhieuMuon', N'U') IS NOT NULL DROP TABLE dbo.tbPhieuMuon;
IF OBJECT_ID(N'dbo.tbDocGia', N'U') IS NOT NULL DROP TABLE dbo.tbDocGia;
IF OBJECT_ID(N'dbo.tbSach', N'U') IS NOT NULL DROP TABLE dbo.tbSach;
IF OBJECT_ID(N'dbo.tbTheLoai', N'U') IS NOT NULL DROP TABLE dbo.tbTheLoai;
GO

-- ============================================================================
-- 1. BẢNG THỂ LOẠI (tbTheLoai)
-- ============================================================================
CREATE TABLE dbo.tbTheLoai (
    MaTheLoai   VARCHAR(10)     NOT NULL CONSTRAINT PK_tbTheLoai PRIMARY KEY,
    TenTheLoai  NVARCHAR(100)   NOT NULL CONSTRAINT UQ_tbTheLoai_Ten UNIQUE,
    MoTa        NVARCHAR(255)   NULL
);
GO

-- ============================================================================
-- 2. BẢNG SÁCH (tbSach)
-- ============================================================================
CREATE TABLE dbo.tbSach (
    MaSach      VARCHAR(10)     NOT NULL CONSTRAINT PK_tbSach PRIMARY KEY,
    MaTheLoai   VARCHAR(10)     NOT NULL CONSTRAINT FK_tbSach_tbTheLoai FOREIGN KEY REFERENCES dbo.tbTheLoai(MaTheLoai),
    TenSach     NVARCHAR(200)   NOT NULL,
    TacGia      NVARCHAR(100)   NOT NULL,
    NhaXuatBan  NVARCHAR(100)   NOT NULL,
    NamXB       INT             NOT NULL CONSTRAINT CK_tbSach_NamXB CHECK (NamXB BETWEEN 1990 AND 2026),
    ISBN        VARCHAR(25)     NOT NULL CONSTRAINT UQ_tbSach_ISBN UNIQUE,
    DonGia      DECIMAL(18,0)   NOT NULL CONSTRAINT CK_tbSach_DonGia CHECK (DonGia > 0),
    SoLuongTon  INT             NOT NULL CONSTRAINT CK_tbSach_SoLuongTon CHECK (SoLuongTon >= 0)
);
GO

-- ============================================================================
-- 3. BẢNG ĐỘC GIẢ (tbDocGia)
-- ============================================================================
CREATE TABLE dbo.tbDocGia (
    MaDocGia    VARCHAR(10)     NOT NULL CONSTRAINT PK_tbDocGia PRIMARY KEY,
    HoTen       NVARCHAR(100)   NOT NULL,
    NgaySinh    DATE            NOT NULL,
    Email       VARCHAR(100)    NOT NULL,
    DienThoai   VARCHAR(15)     NOT NULL,
    NgayCapThe  DATE            NOT NULL,
    HanThe      DATE            NOT NULL,
    CONSTRAINT CK_tbDocGia_HanThe CHECK (HanThe >= NgayCapThe)
);
GO

-- ============================================================================
-- 4. BẢNG PHIẾU MƯỢN (tbPhieuMuon)
-- ============================================================================
CREATE TABLE dbo.tbPhieuMuon (
    MaPhieuMuon     VARCHAR(10)     NOT NULL CONSTRAINT PK_tbPhieuMuon PRIMARY KEY,
    MaDocGia        VARCHAR(10)     NOT NULL CONSTRAINT FK_tbPhieuMuon_tbDocGia FOREIGN KEY REFERENCES dbo.tbDocGia(MaDocGia),
    NgayMuon        DATE            NOT NULL CONSTRAINT DF_tbPhieuMuon_NgayMuon DEFAULT (CAST(GETDATE() AS DATE)),
    NgayHenTra      DATE            NOT NULL,
    NgayTraThucTe   DATE            NULL,
    TrangThai       NVARCHAR(30)    NOT NULL CONSTRAINT CK_tbPhieuMuon_TrangThai CHECK (TrangThai IN (N'Đang mượn', N'Đã trả', N'Quá hạn')),
    TienPhat        DECIMAL(18,0)   NOT NULL CONSTRAINT DF_tbPhieuMuon_TienPhat DEFAULT (0) CONSTRAINT CK_tbPhieuMuon_TienPhat CHECK (TienPhat >= 0)
);
GO

-- ============================================================================
-- 5. BẢNG CHI TIẾT MƯỢN (tbChiTietMuon)
-- ============================================================================
CREATE TABLE dbo.tbChiTietMuon (
    MaPhieuMuon         VARCHAR(10)     NOT NULL CONSTRAINT FK_tbChiTietMuon_tbPhieuMuon FOREIGN KEY REFERENCES dbo.tbPhieuMuon(MaPhieuMuon),
    MaSach              VARCHAR(10)     NOT NULL CONSTRAINT FK_tbChiTietMuon_tbSach FOREIGN KEY REFERENCES dbo.tbSach(MaSach),
    SoLuongMuon         INT             NOT NULL CONSTRAINT CK_tbChiTietMuon_SoLuong CHECK (SoLuongMuon BETWEEN 1 AND 5),
    TinhTrangSachKhiTra NVARCHAR(100)   NULL,
    CONSTRAINT PK_tbChiTietMuon PRIMARY KEY (MaPhieuMuon, MaSach)
);
GO

-- ============================================================================
-- 6. BẢNG HÓA ĐƠN BÁN SÁCH (tbHoaDonBanSach)
-- ============================================================================
CREATE TABLE dbo.tbHoaDonBanSach (
    MaHoaDon    VARCHAR(10)     NOT NULL CONSTRAINT PK_tbHoaDonBanSach PRIMARY KEY,
    MaDocGia    VARCHAR(10)     NULL CONSTRAINT FK_tbHoaDonBanSach_tbDocGia FOREIGN KEY REFERENCES dbo.tbDocGia(MaDocGia),
    NgayLap     DATETIME        NOT NULL CONSTRAINT DF_tbHoaDonBanSach_NgayLap DEFAULT (GETDATE()),
    TongTien    DECIMAL(18,0)   NOT NULL CONSTRAINT DF_tbHoaDonBanSach_TongTien DEFAULT (0) CONSTRAINT CK_tbHoaDonBanSach_TongTien CHECK (TongTien >= 0),
    GhiChu      NVARCHAR(255)   NULL
);
GO

-- ============================================================================
-- 7. BẢNG CHI TIẾT HÓA ĐƠN (tbChiTietHoaDon)
-- ============================================================================
CREATE TABLE dbo.tbChiTietHoaDon (
    MaHoaDon    VARCHAR(10)     NOT NULL CONSTRAINT FK_tbChiTietHoaDon_tbHoaDon FOREIGN KEY REFERENCES dbo.tbHoaDonBanSach(MaHoaDon),
    MaSach      VARCHAR(10)     NOT NULL CONSTRAINT FK_tbChiTietHoaDon_tbSach FOREIGN KEY REFERENCES dbo.tbSach(MaSach),
    SoLuongBan  INT             NOT NULL CONSTRAINT CK_tbChiTietHoaDon_SoLuong CHECK (SoLuongBan >= 1),
    DonGiaBan   DECIMAL(18,0)   NOT NULL CONSTRAINT CK_tbChiTietHoaDon_DonGia CHECK (DonGiaBan > 0),
    CONSTRAINT PK_tbChiTietHoaDon PRIMARY KEY (MaHoaDon, MaSach)
);
GO

-- ============================================================================
-- DỮ LIỆU MẪU ĐỒNG BỘ 100% VỚI App_Data/ThuVien.xml
-- ============================================================================
INSERT INTO dbo.tbTheLoai (MaTheLoai, TenTheLoai, MoTa) VALUES
('TL01', N'Công nghệ thông tin', N'Giáo trình lập trình, cơ sở dữ liệu, công nghệ XML và mạng máy tính'),
('TL02', N'Kinh tế & Quản trị', N'Sách quản trị kinh doanh, tài chính doanh nghiệp và khởi nghiệp'),
('TL03', N'Kỹ năng & Ngoại ngữ', N'Tài liệu luyện thi chứng chỉ ngoại ngữ và kỹ năng mềm');

INSERT INTO dbo.tbSach (MaSach, MaTheLoai, TenSach, TacGia, NhaXuatBan, NamXB, ISBN, DonGia, SoLuongTon) VALUES
('S001', 'TL01', N'Công nghệ XML và Ứng dụng Web hiện đại', N'ThS. Ngô Lê Quân', N'NXB Đại học Đà Nẵng', 2025, '978-604-84-1025-4', 125000, 18),
('S002', 'TL01', N'Lập trình C# và LINQ to XML toàn tập', N'Trương Văn Quang', N'NXB Khoa học Kỹ thuật', 2026, '978-604-67-2190-8', 160000, 4),
('S003', 'TL02', N'Quản trị chuỗi cung ứng số', N'Phạm Ngọc Phi', N'NXB Kinh tế TP.HCM', 2025, '978-604-70-3112-5', 145000, 12),
('S004', 'TL03', N'Cẩm nang chinh phục chứng chỉ VSTEP B1', N'Hà Phước Bình', N'NXB Giáo dục Việt Nam', 2025, '978-604-91-0842-1', 110000, 3);

INSERT INTO dbo.tbDocGia (MaDocGia, HoTen, NgaySinh, Email, DienThoai, NgayCapThe, HanThe) VALUES
('DG001', N'Trương Văn Quang', '2006-05-15', 'quang.tv@ute.udn.vn', '0905123456', '2026-01-10', '2027-06-30'),
('DG002', N'Phạm Ngọc Phi', '2006-08-22', 'phi.pn@ute.udn.vn', '0914234567', '2026-01-12', '2027-06-30'),
('DG003', N'Hà Phước Bình', '2006-11-09', 'binh.hp@ute.udn.vn', '0935345678', '2026-02-01', '2027-06-30'),
('DG004', N'Lê Thị Minh Anh', '2005-03-19', 'anh.ltm@ute.udn.vn', '0987456789', '2025-09-01', '2026-11-30');

INSERT INTO dbo.tbPhieuMuon (MaPhieuMuon, MaDocGia, NgayMuon, NgayHenTra, NgayTraThucTe, TrangThai, TienPhat) VALUES
('PM001', 'DG002', '2026-12-01', '2026-12-10', NULL, N'Quá hạn', 60000),
('PM002', 'DG003', '2026-12-08', '2026-12-22', NULL, N'Đang mượn', 0);

INSERT INTO dbo.tbChiTietMuon (MaPhieuMuon, MaSach, SoLuongMuon, TinhTrangSachKhiTra) VALUES
('PM001', 'S001', 1, NULL),
('PM001', 'S002', 1, NULL),
('PM002', 'S004', 1, NULL);

INSERT INTO dbo.tbHoaDonBanSach (MaHoaDon, MaDocGia, NgayLap, TongTien, GhiChu) VALUES
('HD001', 'DG001', '2026-12-15T14:30:00', 270000, N'Mua giáo trình học kỳ I');

INSERT INTO dbo.tbChiTietHoaDon (MaHoaDon, MaSach, SoLuongBan, DonGiaBan) VALUES
('HD001', 'S001', 1, 125000),
('HD001', 'S003', 1, 145000);
GO

-- ============================================================================
-- STORED PROCEDURE ĐỒNG BỘ XML -> SQL SERVER SỬ DỤNG OPENXML & MERGE
-- ============================================================================
CREATE PROCEDURE dbo.sp_DongBoSachTuXml
    @XmlData XML
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @DocHandle INT;

    EXEC sp_xml_preparedocument
        @DocHandle OUTPUT,
        @XmlData,
        '<root xmlns:tv="http://ute.udn.vn/xml/QuanLyThuVien"/>';

    BEGIN TRY
        BEGIN TRANSACTION;

        -- 1. Đồng bộ Danh sách Thể loại trước để đảm bảo khóa ngoại FK_tbSach_tbTheLoai
        MERGE INTO dbo.tbTheLoai AS Target
        USING (
            SELECT MaTheLoai, TenTheLoai, MoTa
            FROM OPENXML(@DocHandle, '/tv:QuanLyThuVien/tv:DanhSachTheLoai/tv:TheLoai', 2)
            WITH (
                MaTheLoai   VARCHAR(10)   '@MaTheLoai',
                TenTheLoai  NVARCHAR(100) 'tv:TenTheLoai',
                MoTa        NVARCHAR(255) 'tv:MoTa'
            )
        ) AS Source
        ON Target.MaTheLoai = Source.MaTheLoai
        WHEN MATCHED THEN
            UPDATE SET
                Target.TenTheLoai = Source.TenTheLoai,
                Target.MoTa = Source.MoTa
        WHEN NOT MATCHED BY TARGET THEN
            INSERT (MaTheLoai, TenTheLoai, MoTa)
            VALUES (Source.MaTheLoai, Source.TenTheLoai, Source.MoTa);

        -- 2. Đồng bộ Danh sách Sách bằng OPENXML + MERGE INTO tbSach
        MERGE INTO dbo.tbSach AS Target
        USING (
            SELECT MaSach, MaTheLoai, TenSach, TacGia, NhaXuatBan, NamXB, ISBN, DonGia, SoLuongTon
            FROM OPENXML(@DocHandle, '/tv:QuanLyThuVien/tv:DanhSachSach/tv:Sach', 2)
            WITH (
                MaSach      VARCHAR(10)   '@MaSach',
                MaTheLoai   VARCHAR(10)   '@MaTheLoai',
                TenSach     NVARCHAR(200) 'tv:TenSach',
                TacGia      NVARCHAR(100) 'tv:TacGia',
                NhaXuatBan  NVARCHAR(100) 'tv:NhaXuatBan',
                NamXB       INT           'tv:NamXB',
                ISBN        VARCHAR(25)   'tv:ISBN',
                DonGia      DECIMAL(18,0) 'tv:DonGia',
                SoLuongTon  INT           'tv:SoLuongTon'
            )
        ) AS Source
        ON Target.MaSach = Source.MaSach
        WHEN MATCHED THEN
            UPDATE SET
                Target.MaTheLoai  = Source.MaTheLoai,
                Target.TenSach    = Source.TenSach,
                Target.TacGia     = Source.TacGia,
                Target.NhaXuatBan = Source.NhaXuatBan,
                Target.NamXB      = Source.NamXB,
                Target.ISBN       = Source.ISBN,
                Target.DonGia     = Source.DonGia,
                Target.SoLuongTon = Source.SoLuongTon
        WHEN NOT MATCHED BY TARGET THEN
            INSERT (MaSach, MaTheLoai, TenSach, TacGia, NhaXuatBan, NamXB, ISBN, DonGia, SoLuongTon)
            VALUES (Source.MaSach, Source.MaTheLoai, Source.TenSach, Source.TacGia, Source.NhaXuatBan, Source.NamXB, Source.ISBN, Source.DonGia, Source.SoLuongTon);

        DECLARE @SoDongBo INT = @@ROWCOUNT;

        COMMIT TRANSACTION;

        EXEC sp_xml_removedocument @DocHandle;

        SELECT @SoDongBo AS SoBanGhiDongBo;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        EXEC sp_xml_removedocument @DocHandle;
        THROW;
    END CATCH
END
GO
