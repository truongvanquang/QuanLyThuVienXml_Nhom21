# HỆ THỐNG QUẢN LÝ THƯ VIỆN VÀ BÁN SÁCH TRỰC TUYẾN

Đồ án môn học **Công nghệ XML** — **Lớp 126CNX01 — Nhóm STT 21**  
Trường Đại học Sư phạm Kỹ thuật — Đại học Đà Nẵng

## Công nghệ sử dụng

- **Backend**: C# / ASP.NET Core 8 (MVC + Web API), `Microsoft.Data.SqlClient`
- **Công nghệ XML**: XML 1.0, XML Schema (XSD), LINQ to XML (`XDocument`), XPath (`XPathNavigator`), XSLT (`XslCompiledTransform`)
- **Cơ sở dữ liệu**: Microsoft SQL Server (`dbQuanLyThuVien` — 7 bảng chuẩn 3NF, `FOR XML PATH`, Stored Procedure `sp_DongBoSachTuXml` sử dụng `OPENXML` + `MERGE`)
- **Frontend**: HTML5, CSS3, JavaScript, AJAX Live Search (`fetch` + `DOMParser`)

## Danh sách thành viên & Phân công nhiệm vụ

| STT | Họ và tên | Mã sinh viên | Vai trò | Tỷ trọng | Nhiệm vụ chính |
| :-: | :--- | :---: | :--- | :---: | :--- |
| 1 | **Trương Văn Quang** | `2415053122232` | Nhóm trưởng | **35%** | Khởi tạo dự án ASP.NET Core 8; thiết kế `ThuVien.xml`, `ThuVien.xsd`; xây dựng `XmlThuVienService.cs` (CRUD sách, kiểm tra XSD, quản lý độc giả, mượn – trả & tính phí phạt) |
| 2 | **Phạm Ngọc Phi** | `2415053122229` | Thành viên | **35%** | Thiết kế CSDL SQL Server `dbQuanLyThuVien.sql` (7 bảng chuẩn 3NF); đồng bộ 2 chiều SQL Server ↔ XML (`FOR XML PATH` & `sp_DongBoSachTuXml` dùng `OPENXML`); kiểm thử XSD & bộ truy vấn XPath |
| 3 | **Hà Phước Bình** | `2415053122203` | Thành viên | **30%** | Thiết kế `ThuVien.xsl` (Trang chủ KPI & Hóa đơn bán sách); xây dựng API `SachApiController.cs` (`/api/sach/search-xml`); giao diện Web & AJAX Live Search (`live-search.js` với `DOMParser`) |

## Hướng dẫn cài đặt và chạy dự án

### 1. Khởi tạo cơ sở dữ liệu SQL Server
1. Mở **SQL Server Management Studio (SSMS)** và kết nối tới SQL Server cục bộ (`localhost`).
2. Mở và thực thi toàn bộ kịch bản tại `Database/dbQuanLyThuVien.sql` để tạo CSDL `dbQuanLyThuVien` (7 bảng 3NF, dữ liệu mẫu và Stored Procedure `sp_DongBoSachTuXml`).
3. Kiểm tra chuỗi kết nối `DefaultConnection` trong `appsettings.json` (mặc định: `Server=localhost;Database=dbQuanLyThuVien;Trusted_Connection=True;TrustServerCertificate=True;`).

### 2. Chạy ứng dụng Web
Mở terminal tại thư mục gốc dự án và chạy:

```powershell
dotnet run
```

Sau đó truy cập trình duyệt tại `http://localhost:5000` (hoặc `/Account/Login`).

### Tài khoản đăng nhập mẫu (mật khẩu: `123456`)
- **Admin**: `admin.quang@ute.udn.vn`
- **Thủ thư / Bán hàng**: `thuthu.phi@ute.udn.vn`
- **Độc giả / Khách**: `DG003`
