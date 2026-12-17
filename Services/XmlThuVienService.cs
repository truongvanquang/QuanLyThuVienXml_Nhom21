using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using System.Xml.XPath;
using System.Xml.Xsl;
using QuanLyThuVienXml.Models;

namespace QuanLyThuVienXml.Services;

public class XmlThuVienService
{
    public const string TargetNamespace = "http://ute.udn.vn/xml/QuanLyThuVien";
    public static readonly XNamespace Ns = TargetNamespace;

    private static readonly object _fileLock = new();
    private readonly IWebHostEnvironment _env;

    public XmlThuVienService(IWebHostEnvironment env)
    {
        _env = env;
    }

    public string XmlFilePath => Path.Combine(_env.ContentRootPath, "App_Data", "ThuVien.xml");
    public string XsdFilePath => Path.Combine(_env.ContentRootPath, "App_Data", "ThuVien.xsd");
    public string XsltFilePath => Path.Combine(_env.WebRootPath, "xslt", "ThuVien.xsl");

    private XmlSchemaSet LoadSchemaSet()
    {
        var schemas = new XmlSchemaSet();
        schemas.Add(TargetNamespace, XsdFilePath);
        schemas.Compile();
        return schemas;
    }

    public XDocument LoadDocument()
    {
        lock (_fileLock)
        {
            return XDocument.Load(XmlFilePath, LoadOptions.SetLineInfo);
        }
    }

    public string ReadRawXml()
    {
        lock (_fileLock)
        {
            return File.ReadAllText(XmlFilePath, Encoding.UTF8);
        }
    }

    private static string SerializeDocument(XDocument doc)
    {
        var settings = new XmlWriterSettings
        {
            Indent = true,
            IndentChars = "  ",
            Encoding = new UTF8Encoding(false),
            OmitXmlDeclaration = false
        };

        using var ms = new MemoryStream();
        using (var writer = XmlWriter.Create(ms, settings))
        {
            doc.Save(writer);
        }
        return Encoding.UTF8.GetString(ms.ToArray());
    }

    // =========================================================================
    // BR01 & BR06: KIỂM TRA HỢP LỆ XSD BÁO LỖI CHI TIẾT DÒNG / CỘT
    // =========================================================================
    public KetQuaXsdViewModel ValidateXmlContent(string xmlContent, string tenTep = "ThuVien.xml")
    {
        var result = new KetQuaXsdViewModel
        {
            TenTep = tenTep,
            NoiDungXml = xmlContent ?? string.Empty
        };

        if (string.IsNullOrWhiteSpace(xmlContent))
        {
            result.HopLe = false;
            result.DanhSachLoi.Add("[Error] Dòng 1, cột 1: Nội dung tệp XML trống.");
            result.ThongBao = "Tệp XML trống, không thể kiểm tra hợp lệ.";
            return result;
        }

        try
        {
            var doc = XDocument.Parse(xmlContent, LoadOptions.SetLineInfo);
            var schemas = LoadSchemaSet();
            var errors = new List<string>();

            doc.Validate(schemas, (sender, e) =>
            {
                int line = e.Exception?.LineNumber ?? 0;
                int pos = e.Exception?.LinePosition ?? 0;
                if (line == 0 && sender is IXmlLineInfo info && info.HasLineInfo())
                {
                    line = info.LineNumber;
                    pos = info.LinePosition;
                }
                errors.Add($"[{e.Severity}] Dòng {line}, cột {pos}: {e.Message}");
            }, true);

            result.DanhSachLoi = errors;
            result.HopLe = errors.Count == 0;
            result.ThongBao = result.HopLe
                ? $"Hợp lệ 100% theo lược đồ ThuVien.xsd ({tenTep})."
                : $"Phát hiện {errors.Count} lỗi vi phạm lược đồ ThuVien.xsd trong tệp {tenTep}.";
        }
        catch (XmlException ex)
        {
            result.HopLe = false;
            result.DanhSachLoi.Add($"[Error] Dòng {ex.LineNumber}, cột {ex.LinePosition}: Lỗi cú pháp XML (Well-formed) — {ex.Message}");
            result.ThongBao = "Tệp XML không đúng cấu trúc cú pháp (not well-formed).";
        }
        catch (Exception ex)
        {
            result.HopLe = false;
            result.DanhSachLoi.Add($"[Error] Dòng 0, cột 0: {ex.Message}");
            result.ThongBao = "Lỗi hệ thống khi kiểm tra lược đồ XSD.";
        }

        return result;
    }

    public KetQuaXsdViewModel ValidateCurrentFile()
    {
        var content = ReadRawXml();
        return ValidateXmlContent(content, "ThuVien.xml");
    }

    public (bool Success, List<string> Errors) SaveWithValidation(XDocument doc)
    {
        lock (_fileLock)
        {
            var xmlText = SerializeDocument(doc);
            var check = ValidateXmlContent(xmlText, "ThuVien.xml");
            if (!check.HopLe)
            {
                return (false, check.DanhSachLoi);
            }

            File.WriteAllText(XmlFilePath, xmlText, new UTF8Encoding(false));
            return (true, new List<string>());
        }
    }

    public (bool Success, List<string> Errors) OverwriteWithValidation(string xmlContent)
    {
        lock (_fileLock)
        {
            var check = ValidateXmlContent(xmlContent, "ThuVien.xml");
            if (!check.HopLe)
            {
                return (false, check.DanhSachLoi);
            }

            var doc = XDocument.Parse(xmlContent, LoadOptions.SetLineInfo);
            var formatted = SerializeDocument(doc);
            File.WriteAllText(XmlFilePath, formatted, new UTF8Encoding(false));
            return (true, new List<string>());
        }
    }

    // =========================================================================
    // TỆP MẪU LỖI XSD (Sach_Import_Test.xml) CHO GIẢNG VIÊN KIỂM THỬ
    // =========================================================================
    public string GenerateInvalidSampleXml()
    {
        return """
<?xml version="1.0" encoding="utf-8"?>
<QuanLyThuVien xmlns="http://ute.udn.vn/xml/QuanLyThuVien"
               xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"
               xsi:schemaLocation="http://ute.udn.vn/xml/QuanLyThuVien ThuVien.xsd">
  <DanhSachTheLoai>
    <TheLoai MaTheLoai="TL01">
      <TenTheLoai>Công nghệ thông tin</TenTheLoai>
      <MoTa>Giáo trình lập trình, cơ sở dữ liệu, công nghệ XML và mạng máy tính</MoTa>
    </TheLoai>
  </DanhSachTheLoai>

  <DanhSachSach>
    <!-- Lỗi 1: MaSach='BOOK01' vi phạm pattern S[0-9]{3} của MaSachType -->
    <!-- Lỗi 2: DonGia='-50000' vi phạm ràng buộc minExclusive='0' của DonGiaType -->
    <Sach MaSach="BOOK01" MaTheLoai="TL01">
      <TenSach>Sách kiểm thử vi phạm lược đồ XSD</TenSach>
      <TacGia>Nhóm STT 21 — Lớp 126CNX01</TacGia>
      <NhaXuatBan>NXB Đại học Đà Nẵng</NhaXuatBan>
      <NamXB>2026</NamXB>
      <ISBN>978-604-84-9999-1</ISBN>
      <DonGia>-50000</DonGia>
      <SoLuongTon>10</SoLuongTon>
    </Sach>
  </DanhSachSach>

  <DanhSachDocGia />
  <DanhSachPhieuMuon />
  <DanhSachHoaDon />
</QuanLyThuVien>
""";
    }

    // =========================================================================
    // CRUD THỂ LOẠI
    // =========================================================================
    public List<TheLoai> GetAllTheLoai()
    {
        var doc = LoadDocument();
        var sachList = doc.Descendants(Ns + "Sach").ToList();

        return doc.Descendants(Ns + "TheLoai")
            .Select(el =>
            {
                var ma = (string?)el.Attribute("MaTheLoai") ?? string.Empty;
                return new TheLoai
                {
                    MaTheLoai = ma,
                    TenTheLoai = (string?)el.Element(Ns + "TenTheLoai") ?? string.Empty,
                    MoTa = (string?)el.Element(Ns + "MoTa"),
                    SoDauSach = sachList.Count(s => (string?)s.Attribute("MaTheLoai") == ma)
                };
            })
            .OrderBy(t => t.MaTheLoai)
            .ToList();
    }

    public (bool Success, List<string> Errors) AddTheLoai(TheLoai model)
    {
        var doc = LoadDocument();
        var container = doc.Root?.Element(Ns + "DanhSachTheLoai");
        if (container == null)
            return (false, new List<string> { "Không tìm thấy nút <DanhSachTheLoai> trong ThuVien.xml." });

        var newEl = new XElement(Ns + "TheLoai",
            new XAttribute("MaTheLoai", model.MaTheLoai.Trim()),
            new XElement(Ns + "TenTheLoai", model.TenTheLoai.Trim()),
            new XElement(Ns + "MoTa", model.MoTa?.Trim() ?? string.Empty)
        );
        container.Add(newEl);
        return SaveWithValidation(doc);
    }

    public (bool Success, List<string> Errors) DeleteTheLoai(string maTheLoai)
    {
        var doc = LoadDocument();
        var target = doc.Descendants(Ns + "TheLoai")
            .FirstOrDefault(e => (string?)e.Attribute("MaTheLoai") == maTheLoai);

        if (target == null)
            return (false, new List<string> { $"Không tìm thấy thể loại '{maTheLoai}'." });

        target.Remove();
        return SaveWithValidation(doc);
    }

    // =========================================================================
    // CRUD SÁCH (LINQ TO XML + XSD GUARD)
    // =========================================================================
    public List<Sach> GetAllSach()
    {
        var doc = LoadDocument();
        var mapTheLoai = doc.Descendants(Ns + "TheLoai")
            .ToDictionary(
                e => (string?)e.Attribute("MaTheLoai") ?? string.Empty,
                e => (string?)e.Element(Ns + "TenTheLoai") ?? string.Empty
            );

        return doc.Descendants(Ns + "Sach")
            .Select(el =>
            {
                var maTl = (string?)el.Attribute("MaTheLoai") ?? string.Empty;
                return new Sach
                {
                    MaSach = (string?)el.Attribute("MaSach") ?? string.Empty,
                    MaTheLoai = maTl,
                    TenTheLoai = mapTheLoai.GetValueOrDefault(maTl, maTl),
                    TenSach = (string?)el.Element(Ns + "TenSach") ?? string.Empty,
                    TacGia = (string?)el.Element(Ns + "TacGia") ?? string.Empty,
                    NhaXuatBan = (string?)el.Element(Ns + "NhaXuatBan") ?? string.Empty,
                    NamXB = int.TryParse((string?)el.Element(Ns + "NamXB"), out var nam) ? nam : 2025,
                    ISBN = (string?)el.Element(Ns + "ISBN") ?? string.Empty,
                    DonGia = decimal.TryParse((string?)el.Element(Ns + "DonGia"), NumberStyles.Any, CultureInfo.InvariantCulture, out var gia) ? gia : 0,
                    SoLuongTon = int.TryParse((string?)el.Element(Ns + "SoLuongTon"), out var ton) ? ton : 0
                };
            })
            .OrderBy(s => s.MaSach)
            .ToList();
    }

    public Sach? GetSachById(string maSach) =>
        GetAllSach().FirstOrDefault(s => s.MaSach.Equals(maSach, StringComparison.OrdinalIgnoreCase));

    public string GenerateNextMaSach()
    {
        var maxNum = GetAllSach()
            .Select(s => s.MaSach.StartsWith("S") && int.TryParse(s.MaSach[1..], out var n) ? n : 0)
            .DefaultIfEmpty(0)
            .Max();
        return $"S{maxNum + 1:000}";
    }

    public (bool Success, List<string> Errors) AddSach(Sach model)
    {
        var doc = LoadDocument();
        var container = doc.Root?.Element(Ns + "DanhSachSach");
        if (container == null)
            return (false, new List<string> { "Không tìm thấy nút <DanhSachSach>." });

        var newEl = new XElement(Ns + "Sach",
            new XAttribute("MaSach", model.MaSach.Trim()),
            new XAttribute("MaTheLoai", model.MaTheLoai.Trim()),
            new XElement(Ns + "TenSach", model.TenSach.Trim()),
            new XElement(Ns + "TacGia", model.TacGia.Trim()),
            new XElement(Ns + "NhaXuatBan", model.NhaXuatBan.Trim()),
            new XElement(Ns + "NamXB", model.NamXB.ToString(CultureInfo.InvariantCulture)),
            new XElement(Ns + "ISBN", model.ISBN.Trim()),
            new XElement(Ns + "DonGia", model.DonGia.ToString("0", CultureInfo.InvariantCulture)),
            new XElement(Ns + "SoLuongTon", model.SoLuongTon.ToString(CultureInfo.InvariantCulture))
        );

        container.Add(newEl);
        return SaveWithValidation(doc);
    }

    public (bool Success, List<string> Errors) UpdateSach(Sach model)
    {
        var doc = LoadDocument();
        var el = doc.Descendants(Ns + "Sach")
            .FirstOrDefault(e => (string?)e.Attribute("MaSach") == model.MaSach.Trim());

        if (el == null)
            return (false, new List<string> { $"Không tìm thấy đầu sách '{model.MaSach}'." });

        el.SetAttributeValue("MaTheLoai", model.MaTheLoai.Trim());
        el.SetElementValue(Ns + "TenSach", model.TenSach.Trim());
        el.SetElementValue(Ns + "TacGia", model.TacGia.Trim());
        el.SetElementValue(Ns + "NhaXuatBan", model.NhaXuatBan.Trim());
        el.SetElementValue(Ns + "NamXB", model.NamXB.ToString(CultureInfo.InvariantCulture));
        el.SetElementValue(Ns + "ISBN", model.ISBN.Trim());
        el.SetElementValue(Ns + "DonGia", model.DonGia.ToString("0", CultureInfo.InvariantCulture));
        el.SetElementValue(Ns + "SoLuongTon", model.SoLuongTon.ToString(CultureInfo.InvariantCulture));

        return SaveWithValidation(doc);
    }

    public (bool Success, List<string> Errors) DeleteSach(string maSach)
    {
        var doc = LoadDocument();
        var el = doc.Descendants(Ns + "Sach")
            .FirstOrDefault(e => (string?)e.Attribute("MaSach") == maSach);

        if (el == null)
            return (false, new List<string> { $"Không tìm thấy đầu sách '{maSach}'." });

        el.Remove();
        return SaveWithValidation(doc);
    }

    // =========================================================================
    // QUẢN LÝ ĐỘC GIẢ + GIA HẠN THẺ (+6 THÁNG)
    // =========================================================================
    public List<DocGia> GetAllDocGia()
    {
        var doc = LoadDocument();
        return doc.Descendants(Ns + "DocGia")
            .Select(el => new DocGia
            {
                MaDocGia = (string?)el.Attribute("MaDocGia") ?? string.Empty,
                HoTen = (string?)el.Element(Ns + "HoTen") ?? string.Empty,
                NgaySinh = DateTime.TryParse((string?)el.Element(Ns + "NgaySinh"), out var ns) ? ns : DateTime.Today,
                Email = (string?)el.Element(Ns + "Email") ?? string.Empty,
                DienThoai = (string?)el.Element(Ns + "DienThoai") ?? string.Empty,
                NgayCapThe = DateTime.TryParse((string?)el.Element(Ns + "NgayCapThe"), out var nc) ? nc : DateTime.Today,
                HanThe = DateTime.TryParse((string?)el.Element(Ns + "HanThe"), out var ht) ? ht : DateTime.Today
            })
            .OrderBy(d => d.MaDocGia)
            .ToList();
    }

    public string GenerateNextMaDocGia()
    {
        var maxNum = GetAllDocGia()
            .Select(d => d.MaDocGia.StartsWith("DG") && int.TryParse(d.MaDocGia[2..], out var n) ? n : 0)
            .DefaultIfEmpty(0)
            .Max();
        return $"DG{maxNum + 1:000}";
    }

    public (bool Success, List<string> Errors) AddDocGia(DocGia model)
    {
        if (model.HanThe.Date < model.NgayCapThe.Date)
            return (false, new List<string> { "Hạn thẻ phải lớn hơn hoặc bằng ngày cấp thẻ." });

        var doc = LoadDocument();
        var container = doc.Root?.Element(Ns + "DanhSachDocGia");
        if (container == null)
            return (false, new List<string> { "Không tìm thấy nút <DanhSachDocGia>." });

        var newEl = new XElement(Ns + "DocGia",
            new XAttribute("MaDocGia", model.MaDocGia.Trim()),
            new XElement(Ns + "HoTen", model.HoTen.Trim()),
            new XElement(Ns + "NgaySinh", model.NgaySinh.ToString("yyyy-MM-dd")),
            new XElement(Ns + "Email", model.Email.Trim()),
            new XElement(Ns + "DienThoai", model.DienThoai.Trim()),
            new XElement(Ns + "NgayCapThe", model.NgayCapThe.ToString("yyyy-MM-dd")),
            new XElement(Ns + "HanThe", model.HanThe.ToString("yyyy-MM-dd"))
        );

        container.Add(newEl);
        return SaveWithValidation(doc);
    }

    public (bool Success, List<string> Errors, DateTime? HanTheMoi) GiaHanThe(string maDocGia, int soThang = 6)
    {
        var doc = LoadDocument();
        var el = doc.Descendants(Ns + "DocGia")
            .FirstOrDefault(e => (string?)e.Attribute("MaDocGia") == maDocGia);

        if (el == null)
            return (false, new List<string> { $"Không tìm thấy độc giả '{maDocGia}'." }, null);

        var hanHienTai = DateTime.TryParse((string?)el.Element(Ns + "HanThe"), out var ht) ? ht : DateTime.Today;
        var mocGiaHan = hanHienTai.Date < DateTime.Today ? DateTime.Today : hanHienTai.Date;
        var hanMoi = mocGiaHan.AddMonths(soThang);

        el.SetElementValue(Ns + "HanThe", hanMoi.ToString("yyyy-MM-dd"));
        var (ok, errors) = SaveWithValidation(doc);
        return (ok, errors, ok ? hanMoi : null);
    }

    // =========================================================================
    // BR03: QUẢN LÝ MƯỢN – TRẢ SÁCH & TÍNH PHÍ PHẠT TỰ ĐỘNG
    // =========================================================================
    public List<PhieuMuon> GetAllPhieuMuon()
    {
        var doc = LoadDocument();
        var mapDocGia = doc.Descendants(Ns + "DocGia")
            .ToDictionary(
                e => (string?)e.Attribute("MaDocGia") ?? string.Empty,
                e => (string?)e.Element(Ns + "HoTen") ?? string.Empty
            );
        var mapSach = doc.Descendants(Ns + "Sach")
            .ToDictionary(
                e => (string?)e.Attribute("MaSach") ?? string.Empty,
                e => (string?)e.Element(Ns + "TenSach") ?? string.Empty
            );

        return doc.Descendants(Ns + "PhieuMuon")
            .Select(el =>
            {
                var maDg = (string?)el.Attribute("MaDocGia") ?? string.Empty;
                var ngayTraStr = (string?)el.Element(Ns + "NgayTraThucTe");
                DateTime? ngayTra = DateTime.TryParse(ngayTraStr, out var nt) ? nt : null;

                var chiTiet = el.Element(Ns + "ChiTietMuon")?
                    .Elements(Ns + "MucMuon")
                    .Select(m =>
                    {
                        var maS = (string?)m.Attribute("MaSach") ?? string.Empty;
                        return new MucMuon
                        {
                            MaSach = maS,
                            TenSach = mapSach.GetValueOrDefault(maS, maS),
                            SoLuong = int.TryParse((string?)m.Element(Ns + "SoLuong"), out var sl) ? sl : 1,
                            TinhTrangKhiTra = (string?)m.Element(Ns + "TinhTrangKhiTra")
                        };
                    }).ToList() ?? new List<MucMuon>();

                return new PhieuMuon
                {
                    MaPhieuMuon = (string?)el.Attribute("MaPhieuMuon") ?? string.Empty,
                    MaDocGia = maDg,
                    TenDocGia = mapDocGia.GetValueOrDefault(maDg, maDg),
                    NgayMuon = DateTime.TryParse((string?)el.Element(Ns + "NgayMuon"), out var nm) ? nm : DateTime.Today,
                    NgayHenTra = DateTime.TryParse((string?)el.Element(Ns + "NgayHenTra"), out var nh) ? nh : DateTime.Today,
                    NgayTraThucTe = ngayTra,
                    TrangThai = (string?)el.Element(Ns + "TrangThai") ?? "Đang mượn",
                    TienPhat = decimal.TryParse((string?)el.Element(Ns + "TienPhat"), NumberStyles.Any, CultureInfo.InvariantCulture, out var tp) ? tp : 0,
                    ChiTietMuon = chiTiet
                };
            })
            .OrderByDescending(p => p.MaPhieuMuon)
            .ToList();
    }

    public string GenerateNextMaPhieuMuon()
    {
        var maxNum = GetAllPhieuMuon()
            .Select(p => p.MaPhieuMuon.StartsWith("PM") && int.TryParse(p.MaPhieuMuon[2..], out var n) ? n : 0)
            .DefaultIfEmpty(0)
            .Max();
        return $"PM{maxNum + 1:000}";
    }

    public (bool Success, string Message, List<string> Errors) LapPhieuMuon(
        string maDocGia,
        DateTime ngayMuon,
        DateTime ngayHenTra,
        List<(string MaSach, int SoLuong)> danhSachMuon)
    {
        var errors = new List<string>();
        if (danhSachMuon == null || danhSachMuon.Count == 0)
            return (false, "Vui lòng chọn ít nhất 1 đầu sách để lập phiếu mượn.", errors);

        if (ngayHenTra.Date < ngayMuon.Date)
            return (false, "Ngày hẹn trả phải lớn hơn hoặc bằng ngày mượn.", errors);

        var doc = LoadDocument();
        var docGiaEl = doc.Descendants(Ns + "DocGia")
            .FirstOrDefault(d => (string?)d.Attribute("MaDocGia") == maDocGia);

        if (docGiaEl == null)
            return (false, $"Không tìm thấy độc giả mã '{maDocGia}'.", errors);

        // BR03: Kiểm tra hạn thẻ độc giả
        var hanThe = DateTime.Parse((string)docGiaEl.Element(Ns + "HanThe")!);
        var hoTen = (string?)docGiaEl.Element(Ns + "HoTen") ?? maDocGia;
        if (hanThe.Date < ngayMuon.Date)
        {
            return (false,
                $"Từ chối lập phiếu (BR03): Thẻ độc giả {maDocGia} — {hoTen} đã hết hạn vào ngày {hanThe:dd/MM/yyyy}. Vui lòng gia hạn thẻ trước khi mượn sách.",
                errors);
        }

        // Gộp các dòng trùng MaSach
        var gopItems = danhSachMuon
            .Where(x => !string.IsNullOrWhiteSpace(x.MaSach) && x.SoLuong > 0)
            .GroupBy(x => x.MaSach)
            .Select(g => (MaSach: g.Key, SoLuong: g.Sum(x => x.SoLuong)))
            .ToList();

        if (gopItems.Count == 0)
            return (false, "Số lượng sách mượn không hợp lệ.", errors);

        // Kiểm tra tồn kho và giới hạn 1..5 cuốn/đầu sách
        var sachElements = new List<(XElement Element, int SoLuong)>();
        foreach (var item in gopItems)
        {
            if (item.SoLuong < 1 || item.SoLuong > 5)
                return (false, $"Số lượng mượn của sách '{item.MaSach}' phải nằm trong khoảng 1..5 cuốn theo quy định XSD.", errors);

            var sachEl = doc.Descendants(Ns + "Sach")
                .FirstOrDefault(s => (string?)s.Attribute("MaSach") == item.MaSach);
            if (sachEl == null)
                return (false, $"Không tìm thấy sách mã '{item.MaSach}'.", errors);

            var tonKho = int.Parse((string)sachEl.Element(Ns + "SoLuongTon")!);
            var tenSach = (string?)sachEl.Element(Ns + "TenSach") ?? item.MaSach;
            if (tonKho < item.SoLuong)
                return (false, $"Không đủ tồn kho cho sách '{tenSach}' (Còn {tonKho}, yêu cầu mượn {item.SoLuong}).", errors);

            sachElements.Add((sachEl, item.SoLuong));
        }

        // Trừ tồn kho
        foreach (var (sachEl, sl) in sachElements)
        {
            var tonMoi = int.Parse((string)sachEl.Element(Ns + "SoLuongTon")!) - sl;
            sachEl.SetElementValue(Ns + "SoLuongTon", tonMoi.ToString(CultureInfo.InvariantCulture));
        }

        // Tạo mã phiếu mượn mới và thêm vào XML
        var maPhieu = GenerateNextMaPhieuMuon();
        var trangThai = ngayHenTra.Date < DateTime.Today ? "Quá hạn" : "Đang mượn";

        var phieuEl = new XElement(Ns + "PhieuMuon",
            new XAttribute("MaPhieuMuon", maPhieu),
            new XAttribute("MaDocGia", maDocGia),
            new XElement(Ns + "NgayMuon", ngayMuon.ToString("yyyy-MM-dd")),
            new XElement(Ns + "NgayHenTra", ngayHenTra.ToString("yyyy-MM-dd")),
            new XElement(Ns + "TrangThai", trangThai),
            new XElement(Ns + "TienPhat", "0"),
            new XElement(Ns + "ChiTietMuon",
                gopItems.Select(i => new XElement(Ns + "MucMuon",
                    new XAttribute("MaSach", i.MaSach),
                    new XElement(Ns + "SoLuong", i.SoLuong.ToString(CultureInfo.InvariantCulture))
                ))
            )
        );

        doc.Root!.Element(Ns + "DanhSachPhieuMuon")!.Add(phieuEl);

        var (ok, xsdErrors) = SaveWithValidation(doc);
        if (!ok)
            return (false, "Không thể lưu phiếu mượn do vi phạm lược đồ ThuVien.xsd.", xsdErrors);

        return (true, $"Lập phiếu mượn {maPhieu} thành công cho độc giả {hoTen} và đã cập nhật tồn kho XML.", errors);
    }

    public (bool Success, string Message, decimal TienPhat, int SoNgayTre, List<string> Errors) TraSachVaTinhPhat(
        string maPhieuMuon,
        DateTime ngayTraThucTe,
        string? tinhTrangKhiTra = "Nguyên vẹn")
    {
        var doc = LoadDocument();
        var phieu = doc.Descendants(Ns + "PhieuMuon")
            .FirstOrDefault(p => (string?)p.Attribute("MaPhieuMuon") == maPhieuMuon);

        if (phieu == null)
            return (false, $"Không tìm thấy phiếu mượn '{maPhieuMuon}'.", 0, 0, new List<string>());

        var trangThaiHienTai = (string?)phieu.Element(Ns + "TrangThai");
        if (trangThaiHienTai == "Đã trả")
            return (false, $"Phiếu mượn '{maPhieuMuon}' đã được trả trước đó.", 0, 0, new List<string>());

        var ngayHenTra = DateTime.Parse((string)phieu.Element(Ns + "NgayHenTra")!);
        var mucMuons = phieu.Element(Ns + "ChiTietMuon")?.Elements(Ns + "MucMuon").ToList() ?? new List<XElement>();

        int tongSoCuon = 0;
        foreach (var muc in mucMuons)
        {
            var maSach = (string)muc.Attribute("MaSach")!;
            var sl = int.Parse((string)muc.Element(Ns + "SoLuong")!);
            tongSoCuon += sl;

            // Hoàn trả tồn kho
            var sachEl = doc.Descendants(Ns + "Sach")
                .FirstOrDefault(s => (string?)s.Attribute("MaSach") == maSach);
            if (sachEl != null)
            {
                var tonMoi = int.Parse((string)sachEl.Element(Ns + "SoLuongTon")!) + sl;
                sachEl.SetElementValue(Ns + "SoLuongTon", tonMoi.ToString(CultureInfo.InvariantCulture));
            }

            if (!string.IsNullOrWhiteSpace(tinhTrangKhiTra))
            {
                muc.SetElementValue(Ns + "TinhTrangKhiTra", tinhTrangKhiTra.Trim());
            }
        }

        // BR03: Tính phí phạt tự động: 5.000đ / cuốn / ngày trễ
        int soNgayTre = Math.Max(0, (ngayTraThucTe.Date - ngayHenTra.Date).Days);
        decimal tienPhat = soNgayTre * 5000m * tongSoCuon;

        // Chèn <NgayTraThucTe> ngay sau <NgayHenTra> bằng AddAfterSelf để giữ đúng thứ tự <xs:sequence>
        var ngayTraEl = phieu.Element(Ns + "NgayTraThucTe");
        if (ngayTraEl == null)
        {
            phieu.Element(Ns + "NgayHenTra")!
                .AddAfterSelf(new XElement(Ns + "NgayTraThucTe", ngayTraThucTe.ToString("yyyy-MM-dd")));
        }
        else
        {
            ngayTraEl.Value = ngayTraThucTe.ToString("yyyy-MM-dd");
        }

        phieu.SetElementValue(Ns + "TrangThai", "Đã trả");
        phieu.SetElementValue(Ns + "TienPhat", tienPhat.ToString("0", CultureInfo.InvariantCulture));

        var (ok, xsdErrors) = SaveWithValidation(doc);
        if (!ok)
            return (false, "Lưu trả sách thất bại do vi phạm ThuVien.xsd.", tienPhat, soNgayTre, xsdErrors);

        var msg = soNgayTre > 0
            ? $"Đã trả phiếu {maPhieuMuon} (hoàn kho {tongSoCuon} cuốn). Trễ {soNgayTre} ngày → Phí phạt: {tienPhat:N0} VNĐ."
            : $"Đã trả phiếu {maPhieuMuon} đúng hạn (hoàn kho {tongSoCuon} cuốn). Không phát sinh phí phạt.";

        return (true, msg, tienPhat, soNgayTre, new List<string>());
    }

    // =========================================================================
    // BR04: BÁN SÁCH TRỰC TUYẾN & HÓA ĐƠN XSLT
    // =========================================================================
    public List<HoaDon> GetAllHoaDon()
    {
        var doc = LoadDocument();
        var mapDocGia = doc.Descendants(Ns + "DocGia")
            .ToDictionary(
                e => (string?)e.Attribute("MaDocGia") ?? string.Empty,
                e => (string?)e.Element(Ns + "HoTen") ?? string.Empty
            );
        var mapSach = doc.Descendants(Ns + "Sach")
            .ToDictionary(
                e => (string?)e.Attribute("MaSach") ?? string.Empty,
                e => (string?)e.Element(Ns + "TenSach") ?? string.Empty
            );

        return doc.Descendants(Ns + "HoaDon")
            .Select(el =>
            {
                var maDg = (string?)el.Attribute("MaDocGia");
                var chiTiet = el.Element(Ns + "ChiTietHoaDon")?
                    .Elements(Ns + "MucMua")
                    .Select(m =>
                    {
                        var maS = (string?)m.Attribute("MaSach") ?? string.Empty;
                        return new MucMua
                        {
                            MaSach = maS,
                            TenSach = mapSach.GetValueOrDefault(maS, maS),
                            SoLuong = int.TryParse((string?)m.Element(Ns + "SoLuong"), out var sl) ? sl : 1,
                            DonGiaBan = decimal.TryParse((string?)m.Element(Ns + "DonGiaBan"), NumberStyles.Any, CultureInfo.InvariantCulture, out var dg) ? dg : 0
                        };
                    }).ToList() ?? new List<MucMua>();

                return new HoaDon
                {
                    MaHoaDon = (string?)el.Attribute("MaHoaDon") ?? string.Empty,
                    MaDocGia = maDg,
                    TenKhachHang = !string.IsNullOrWhiteSpace(maDg)
                        ? mapDocGia.GetValueOrDefault(maDg, maDg)
                        : "Khách vãng lai",
                    NgayLap = DateTime.TryParse((string?)el.Element(Ns + "NgayLap"), out var nl) ? nl : DateTime.Now,
                    TongTien = decimal.TryParse((string?)el.Element(Ns + "TongTien"), NumberStyles.Any, CultureInfo.InvariantCulture, out var tt) ? tt : 0,
                    GhiChu = (string?)el.Element(Ns + "GhiChu"),
                    ChiTietHoaDon = chiTiet
                };
            })
            .OrderByDescending(h => h.MaHoaDon)
            .ToList();
    }

    public string GenerateNextMaHoaDon()
    {
        var maxNum = GetAllHoaDon()
            .Select(h => h.MaHoaDon.StartsWith("HD") && int.TryParse(h.MaHoaDon[2..], out var n) ? n : 0)
            .DefaultIfEmpty(0)
            .Max();
        return $"HD{maxNum + 1:000}";
    }

    public (bool Success, string? MaHoaDon, string Message, List<string> Errors) LapHoaDonBanSach(
        string? maDocGia,
        string? ghiChu,
        List<(string MaSach, int SoLuong)> danhSachMua)
    {
        var errors = new List<string>();
        if (danhSachMua == null || danhSachMua.Count == 0)
            return (false, null, "Vui lòng chọn ít nhất 1 đầu sách để lập hóa đơn bán hàng.", errors);

        var gopItems = danhSachMua
            .Where(x => !string.IsNullOrWhiteSpace(x.MaSach) && x.SoLuong > 0)
            .GroupBy(x => x.MaSach)
            .Select(g => (MaSach: g.Key, SoLuong: g.Sum(x => x.SoLuong)))
            .ToList();

        if (gopItems.Count == 0)
            return (false, null, "Số lượng sách mua phải lớn hơn hoặc bằng 1.", errors);

        var doc = LoadDocument();

        if (!string.IsNullOrWhiteSpace(maDocGia))
        {
            var existsDg = doc.Descendants(Ns + "DocGia")
                .Any(d => (string?)d.Attribute("MaDocGia") == maDocGia);
            if (!existsDg)
                return (false, null, $"Không tìm thấy độc giả '{maDocGia}'.", errors);
        }

        decimal tongTien = 0;
        var resolvedItems = new List<(XElement SachEl, string MaSach, int SoLuong, decimal DonGia)>();

        foreach (var item in gopItems)
        {
            var sachEl = doc.Descendants(Ns + "Sach")
                .FirstOrDefault(s => (string?)s.Attribute("MaSach") == item.MaSach);
            if (sachEl == null)
                return (false, null, $"Không tìm thấy đầu sách '{item.MaSach}'.", errors);

            var tonKho = int.Parse((string)sachEl.Element(Ns + "SoLuongTon")!);
            var tenSach = (string?)sachEl.Element(Ns + "TenSach") ?? item.MaSach;
            if (tonKho < item.SoLuong)
                return (false, null, $"Không đủ tồn kho bán sách '{tenSach}' (Còn {tonKho}, khách đặt {item.SoLuong}).", errors);

            var donGia = decimal.Parse((string)sachEl.Element(Ns + "DonGia")!, CultureInfo.InvariantCulture);
            tongTien += donGia * item.SoLuong;
            resolvedItems.Add((sachEl, item.MaSach, item.SoLuong, donGia));
        }

        // Trừ tồn kho
        foreach (var item in resolvedItems)
        {
            var tonMoi = int.Parse((string)item.SachEl.Element(Ns + "SoLuongTon")!) - item.SoLuong;
            item.SachEl.SetElementValue(Ns + "SoLuongTon", tonMoi.ToString(CultureInfo.InvariantCulture));
        }

        var maHoaDon = GenerateNextMaHoaDon();
        var hoaDonEl = new XElement(Ns + "HoaDon",
            new XAttribute("MaHoaDon", maHoaDon)
        );
        if (!string.IsNullOrWhiteSpace(maDocGia))
            hoaDonEl.Add(new XAttribute("MaDocGia", maDocGia.Trim()));

        hoaDonEl.Add(
            new XElement(Ns + "NgayLap", DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss")),
            new XElement(Ns + "TongTien", tongTien.ToString("0", CultureInfo.InvariantCulture)),
            new XElement(Ns + "GhiChu", string.IsNullOrWhiteSpace(ghiChu) ? "Bán sách trực tuyến tại UTE Store" : ghiChu.Trim()),
            new XElement(Ns + "ChiTietHoaDon",
                resolvedItems.Select(i => new XElement(Ns + "MucMua",
                    new XAttribute("MaSach", i.MaSach),
                    new XElement(Ns + "SoLuong", i.SoLuong.ToString(CultureInfo.InvariantCulture)),
                    new XElement(Ns + "DonGiaBan", i.DonGia.ToString("0", CultureInfo.InvariantCulture))
                ))
            )
        );

        doc.Root!.Element(Ns + "DanhSachHoaDon")!.Add(hoaDonEl);

        var (ok, xsdErrors) = SaveWithValidation(doc);
        if (!ok)
            return (false, null, "Không thể lưu hóa đơn do vi phạm lược đồ ThuVien.xsd.", xsdErrors);

        return (true, maHoaDon, $"Lập hóa đơn {maHoaDon} thành công! Tổng thanh toán: {tongTien:N0} VNĐ.", errors);
    }

    public string? ExportSingleHoaDonXml(string maHoaDon)
    {
        var doc = LoadDocument();
        var hoaDon = doc.Descendants(Ns + "HoaDon")
            .FirstOrDefault(h => (string?)h.Attribute("MaHoaDon") == maHoaDon);
        if (hoaDon == null) return null;

        var maDg = (string?)hoaDon.Attribute("MaDocGia");
        var docGia = !string.IsNullOrWhiteSpace(maDg)
            ? doc.Descendants(Ns + "DocGia").FirstOrDefault(d => (string?)d.Attribute("MaDocGia") == maDg)
            : null;

        var maSachs = hoaDon.Descendants(Ns + "MucMua")
            .Select(m => (string?)m.Attribute("MaSach"))
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .ToHashSet();

        var sachs = doc.Descendants(Ns + "Sach")
            .Where(s => maSachs.Contains((string?)s.Attribute("MaSach")))
            .ToList();

        var maTheLoais = sachs
            .Select(s => (string?)s.Attribute("MaTheLoai"))
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .ToHashSet();

        var theLoais = doc.Descendants(Ns + "TheLoai")
            .Where(t => maTheLoais.Contains((string?)t.Attribute("MaTheLoai")))
            .ToList();

        var exportDoc = new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XElement(Ns + "QuanLyThuVien",
                new XElement(Ns + "DanhSachTheLoai", theLoais.Select(x => new XElement(x))),
                new XElement(Ns + "DanhSachSach", sachs.Select(x => new XElement(x))),
                new XElement(Ns + "DanhSachDocGia", docGia != null ? new[] { new XElement(docGia) } : Array.Empty<XElement>()),
                new XElement(Ns + "DanhSachPhieuMuon"),
                new XElement(Ns + "DanhSachHoaDon", new XElement(hoaDon))
            )
        );

        return SerializeDocument(exportDoc);
    }

    // =========================================================================
    // XSLT TRANSFORMATION (XslCompiledTransform + ThuVien.xsl)
    // =========================================================================
    public string TransformWithXslt(string mode, string? maHoaDon = null)
    {
        lock (_fileLock)
        {
            var xslt = new XslCompiledTransform();
            xslt.Load(XsltFilePath);

            var args = new XsltArgumentList();
            args.AddParam("mode", string.Empty, mode);
            if (!string.IsNullOrWhiteSpace(maHoaDon))
            {
                args.AddParam("maHoaDon", string.Empty, maHoaDon);
            }

            using var xmlReader = XmlReader.Create(XmlFilePath);
            using var sw = new StringWriter();
            xslt.Transform(xmlReader, args, sw);
            return sw.ToString();
        }
    }

    // =========================================================================
    // BR05: TÌM KIẾM TRẢ VỀ XML (CHO WEB API + AJAX LIVE SEARCH)
    // =========================================================================
    public string SearchSachAsXml(string? q)
    {
        var keyword = (q ?? string.Empty).Trim();
        var allSach = GetAllSach();

        var filtered = string.IsNullOrEmpty(keyword)
            ? allSach
            : allSach.Where(s =>
                s.MaSach.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                s.TenSach.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                s.TacGia.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                s.ISBN.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                s.TenTheLoai.Contains(keyword, StringComparison.OrdinalIgnoreCase)
            ).ToList();

        var resultDoc = new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XElement("KetQuaTimKiem",
                new XAttribute("TuKhoa", keyword),
                new XAttribute("TongKetQua", filtered.Count),
                new XAttribute("ThoiGian", DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss")),
                filtered.Select(s => new XElement("Sach",
                    new XAttribute("MaSach", s.MaSach),
                    new XAttribute("MaTheLoai", s.MaTheLoai),
                    new XElement("TenTheLoai", s.TenTheLoai),
                    new XElement("TenSach", s.TenSach),
                    new XElement("TacGia", s.TacGia),
                    new XElement("NhaXuatBan", s.NhaXuatBan),
                    new XElement("NamXB", s.NamXB),
                    new XElement("ISBN", s.ISBN),
                    new XElement("DonGia", s.DonGia.ToString("0", CultureInfo.InvariantCulture)),
                    new XElement("SoLuongTon", s.SoLuongTon),
                    new XElement("CanhBaoTonKho", s.IsSapHet ? "true" : "false"),
                    new XElement("TrangThaiKho", s.TrangThaiKho)
                ))
            )
        );

        return SerializeDocument(resultDoc);
    }

    // =========================================================================
    // BR05: THỰC THI BIỂU THỨC XPATH TRÊN ThuVien.xml (XP01..XP06)
    // =========================================================================
    public (bool Success, string ResultType, int Count, string FormattedXml, List<string> Items, string? Error) ExecuteXPath(string xpathExpr)
    {
        if (string.IsNullOrWhiteSpace(xpathExpr))
            return (false, "Error", 0, string.Empty, new List<string>(), "Biểu thức XPath không được để trống.");

        try
        {
            lock (_fileLock)
            {
                var xpDoc = new XPathDocument(XmlFilePath);
                var nav = xpDoc.CreateNavigator();
                var nsmgr = new XmlNamespaceManager(nav.NameTable);
                nsmgr.AddNamespace("tv", TargetNamespace);

                var expr = nav.Compile(xpathExpr.Trim());
                expr.SetContext(nsmgr);

                var evaluated = nav.Evaluate(expr);
                var items = new List<string>();

                if (evaluated is XPathNodeIterator iterator)
                {
                    var sb = new StringBuilder();
                    sb.AppendLine($"<?xml version=\"1.0\" encoding=\"utf-8\"?>");
                    sb.AppendLine($"<KetQuaXPath BieuThuc=\"{System.Security.SecurityElement.Escape(xpathExpr.Trim())}\" SoNut=\"{iterator.Count}\">");
                    while (iterator.MoveNext())
                    {
                        var current = iterator.Current;
                        if (current == null) continue;
                        if (current.NodeType == XPathNodeType.Element)
                        {
                            var outer = XElement.Parse(current.OuterXml).ToString();
                            sb.AppendLine(outer);
                            items.Add(outer);
                        }
                        else
                        {
                            var val = current.Value;
                            sb.AppendLine($"  <GiaTri>{System.Security.SecurityElement.Escape(val)}</GiaTri>");
                            items.Add(val);
                        }
                    }
                    sb.AppendLine("</KetQuaXPath>");
                    return (true, "NodeSet", items.Count, sb.ToString(), items, null);
                }
                else
                {
                    var scalar = evaluated is double d
                        ? d.ToString("#,##0.##", CultureInfo.InvariantCulture)
                        : evaluated?.ToString() ?? string.Empty;

                    items.Add(scalar);
                    var xmlOut =
                        $"<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
                        $"<KetQuaXPath BieuThuc=\"{System.Security.SecurityElement.Escape(xpathExpr.Trim())}\" Kieu=\"{evaluated?.GetType().Name ?? "Scalar"}\">\n" +
                        $"  <GiaTri>{System.Security.SecurityElement.Escape(scalar)}</GiaTri>\n" +
                        $"</KetQuaXPath>";
                    return (true, evaluated?.GetType().Name ?? "Scalar", 1, xmlOut, items, null);
                }
            }
        }
        catch (Exception ex)
        {
            return (false, "Error", 0, string.Empty, new List<string>(), $"Lỗi XPath: {ex.Message}");
        }
    }
}
