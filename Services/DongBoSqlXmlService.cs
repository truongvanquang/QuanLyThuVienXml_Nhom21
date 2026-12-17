using System.Data;
using System.Text;
using System.Xml.Linq;
using Microsoft.Data.SqlClient;

namespace QuanLyThuVienXml.Services;

public class DongBoSqlXmlService
{
    private readonly string _connectionString;
    private readonly XmlThuVienService _xmlService;

    public DongBoSqlXmlService(IConfiguration configuration, XmlThuVienService xmlService)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=localhost;Database=dbQuanLyThuVien;Trusted_Connection=True;TrustServerCertificate=True;";
        _xmlService = xmlService;
    }

    private string GetFastProbeConnectionString()
    {
        var builder = new SqlConnectionStringBuilder(_connectionString)
        {
            ConnectTimeout = 2
        };
        return builder.ConnectionString;
    }

    public async Task<(bool Connected, string Message)> KiemTraKetNoiSqlAsync()
    {
        try
        {
            await using var conn = new SqlConnection(GetFastProbeConnectionString());
            await conn.OpenAsync();
            return (true, $"Đã kết nối SQL Server: {conn.DataSource} / {conn.Database}");
        }
        catch (Exception ex)
        {
            return (false, $"SQL Server chưa sẵn sàng (hệ thống vẫn hoạt động độc lập với ThuVien.xml). Chi tiết: {ex.Message}");
        }
    }

    // =========================================================================
    // CHIỀU 1: SQL SERVER -> XML BẰNG FOR XML PATH + WITH XMLNAMESPACES
    // =========================================================================
    public async Task<(bool Success, string Message, string? XmlFragment, List<string> Errors)> XuatSachTuSqlRaXmlAsync()
    {
        var errors = new List<string>();
        try
        {
            await using var conn = new SqlConnection(GetFastProbeConnectionString());
            await conn.OpenAsync();

            // 1. Xuất DanhSachTheLoai bằng FOR XML PATH
            const string sqlTheLoai = """
                WITH XMLNAMESPACES (DEFAULT 'http://ute.udn.vn/xml/QuanLyThuVien')
                SELECT
                    MaTheLoai AS [@MaTheLoai],
                    TenTheLoai,
                    MoTa
                FROM dbo.tbTheLoai
                ORDER BY MaTheLoai
                FOR XML PATH('TheLoai'), ROOT('DanhSachTheLoai'), ELEMENTS
                """;

            // 2. Xuất DanhSachSach bằng FOR XML PATH (đúng yêu cầu đề tài)
            const string sqlSach = """
                WITH XMLNAMESPACES (DEFAULT 'http://ute.udn.vn/xml/QuanLyThuVien')
                SELECT
                    MaSach AS [@MaSach],
                    MaTheLoai AS [@MaTheLoai],
                    TenSach,
                    TacGia,
                    NhaXuatBan,
                    NamXB,
                    ISBN,
                    DonGia,
                    SoLuongTon
                FROM dbo.tbSach
                ORDER BY MaSach
                FOR XML PATH('Sach'), ROOT('DanhSachSach'), ELEMENTS
                """;

            var xmlTheLoai = await ReadXmlQueryAsync(conn, sqlTheLoai);
            var xmlSach = await ReadXmlQueryAsync(conn, sqlSach);

            var doc = _xmlService.LoadDocument();
            if (!string.IsNullOrWhiteSpace(xmlTheLoai))
            {
                var elTheLoai = XElement.Parse(xmlTheLoai);
                doc.Root!.Element(XmlThuVienService.Ns + "DanhSachTheLoai")?.ReplaceWith(elTheLoai);
            }

            if (!string.IsNullOrWhiteSpace(xmlSach))
            {
                var elSach = XElement.Parse(xmlSach);
                doc.Root!.Element(XmlThuVienService.Ns + "DanhSachSach")?.ReplaceWith(elSach);
            }

            var (ok, xsdErrors) = _xmlService.SaveWithValidation(doc);
            if (!ok)
            {
                return (false, "Dữ liệu xuất từ SQL Server không đạt chuẩn ThuVien.xsd.", xmlSach, xsdErrors);
            }

            return (true, "Xuất dữ liệu từ SQL Server (FOR XML PATH) ra App_Data/ThuVien.xml và kiểm tra XSD thành công!", xmlSach, errors);
        }
        catch (SqlException ex)
        {
            return (false, $"Không thể kết nối SQL Server để xuất XML: {ex.Message}", null, errors);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi khi xuất XML từ SQL Server: {ex.Message}", null, errors);
        }
    }

    private static async Task<string> ReadXmlQueryAsync(SqlConnection conn, string sql)
    {
        await using var cmd = new SqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync();
        var sb = new StringBuilder();
        while (await reader.ReadAsync())
        {
            if (!reader.IsDBNull(0))
                sb.Append(reader.GetString(0));
        }
        return sb.ToString();
    }

    // =========================================================================
    // CHIỀU 2: XML -> SQL SERVER BẰNG STORED PROCEDURE sp_DongBoSachTuXml (OPENXML)
    // =========================================================================
    public async Task<(bool Success, string Message, List<string> Errors)> DongBoXmlVaoSqlAsync(string xmlContent)
    {
        // Luôn khóa đồng bộ nếu XML không đạt chuẩn XSD (BR01 & BR06)
        var validation = _xmlService.ValidateXmlContent(xmlContent, "XML đồng bộ");
        if (!validation.HopLe)
        {
            return (false,
                "Từ chối đồng bộ vào SQL Server: Dữ liệu XML không hợp lệ theo lược đồ ThuVien.xsd!",
                validation.DanhSachLoi);
        }

        try
        {
            await using var conn = new SqlConnection(GetFastProbeConnectionString());
            await conn.OpenAsync();

            // Bỏ dòng khai báo <?xml ... encoding="utf-8"?> vì chuỗi .NET là UTF-16 khi truyền vào tham số SQL XML
            var xmlWithoutDeclaration = XDocument.Parse(xmlContent).Root!.ToString(SaveOptions.DisableFormatting);

            await using var cmd = new SqlCommand("dbo.sp_DongBoSachTuXml", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("@XmlData", SqlDbType.Xml).Value = xmlWithoutDeclaration;

            var scalar = await cmd.ExecuteScalarAsync();
            int soBanGhi = scalar != null && int.TryParse(scalar.ToString(), out var n) ? n : 0;

            return (true,
                $"Đồng bộ XML -> SQL Server thành công qua Stored Procedure sp_DongBoSachTuXml (OPENXML + MERGE). Số bản ghi sách đã xử lý: {soBanGhi}.",
                new List<string>());
        }
        catch (SqlException ex)
        {
            return (false,
                $"XML đã đạt chuẩn XSD nhưng không thể kết nối SQL Server để gọi sp_DongBoSachTuXml: {ex.Message}",
                new List<string>());
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi đồng bộ XML vào SQL Server: {ex.Message}", new List<string>());
        }
    }
}
