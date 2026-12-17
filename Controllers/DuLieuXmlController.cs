using System.Text;
using Microsoft.AspNetCore.Mvc;
using QuanLyThuVienXml.Models;
using QuanLyThuVienXml.Services;

namespace QuanLyThuVienXml.Controllers;

public class DuLieuXmlController : Controller
{
    private readonly XmlThuVienService _xmlService;
    private readonly DongBoSqlXmlService _sqlService;

    public DuLieuXmlController(XmlThuVienService xmlService, DongBoSqlXmlService sqlService)
    {
        _xmlService = xmlService;
        _sqlService = sqlService;
    }

    [HttpGet]
    public async Task<IActionResult> NhapXuat()
    {
        var model = _xmlService.ValidateCurrentFile();
        var (sqlOk, sqlMsg) = await _sqlService.KiemTraKetNoiSqlAsync();
        model.SqlKetNoiDuoc = sqlOk;
        model.ThongBaoSql = sqlMsg;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> KiemTraXsd(IFormFile? xmlFile, string? rawXmlContent)
    {
        string content = string.Empty;
        string tenTep = "NoiDungNhapTay.xml";

        if (xmlFile != null && xmlFile.Length > 0)
        {
            tenTep = xmlFile.FileName;
            using var reader = new StreamReader(xmlFile.OpenReadStream(), Encoding.UTF8);
            content = await reader.ReadToEndAsync();
        }
        else if (!string.IsNullOrWhiteSpace(rawXmlContent))
        {
            content = rawXmlContent;
        }
        else
        {
            TempData["Error"] = "Vui lòng chọn tệp .xml hoặc dán nội dung XML để kiểm tra hợp lệ theo ThuVien.xsd.";
            return RedirectToAction(nameof(NhapXuat));
        }

        var model = _xmlService.ValidateXmlContent(content, tenTep);
        model.DaKiemTraTepTaiLen = true;

        var (sqlOk, sqlMsg) = await _sqlService.KiemTraKetNoiSqlAsync();
        model.SqlKetNoiDuoc = sqlOk;
        model.ThongBaoSql = sqlMsg;

        return View(nameof(NhapXuat), model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> NapMauLoiDeKiemThu()
    {
        var sampleXml = _xmlService.GenerateInvalidSampleXml();
        var model = _xmlService.ValidateXmlContent(sampleXml, "Sach_Import_Test.xml");
        model.DaKiemTraTepTaiLen = true;

        var (sqlOk, sqlMsg) = await _sqlService.KiemTraKetNoiSqlAsync();
        model.SqlKetNoiDuoc = sqlOk;
        model.ThongBaoSql = sqlMsg;

        return View(nameof(NhapXuat), model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DongBoVaoSql(string? noiDungXml, string? tenTep)
    {
        var xmlToSync = string.IsNullOrWhiteSpace(noiDungXml)
            ? _xmlService.ReadRawXml()
            : noiDungXml;

        var model = _xmlService.ValidateXmlContent(xmlToSync, string.IsNullOrWhiteSpace(tenTep) ? "ThuVien.xml" : tenTep);
        model.DaKiemTraTepTaiLen = true;

        var (sqlOk, sqlMsg) = await _sqlService.KiemTraKetNoiSqlAsync();
        model.SqlKetNoiDuoc = sqlOk;
        model.ThongBaoSql = sqlMsg;

        if (!model.HopLe)
        {
            model.DongBoThanhCong = false;
            model.KetQuaDongBo = "Đã chặn đồng bộ (BR06): Dữ liệu XML chứa lỗi XSD, không được phép đưa vào SQL Server!";
            return View(nameof(NhapXuat), model);
        }

        var (ok, msg, errors) = await _sqlService.DongBoXmlVaoSqlAsync(xmlToSync);
        model.DongBoThanhCong = ok;
        model.KetQuaDongBo = msg;
        if (errors.Count > 0)
            model.DanhSachLoi = errors;

        return View(nameof(NhapXuat), model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> XuatTuSqlRaXml()
    {
        var (ok, msg, _, errors) = await _sqlService.XuatSachTuSqlRaXmlAsync();
        if (ok)
        {
            TempData["Success"] = msg;
        }
        else
        {
            TempData["Error"] = errors.Count > 0 ? $"{msg}\n{string.Join("\n", errors)}" : msg;
        }
        return RedirectToAction(nameof(NhapXuat));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult LuuThanhThuVienXml(string noiDungXml)
    {
        var (ok, errors) = _xmlService.OverwriteWithValidation(noiDungXml);
        if (ok)
        {
            TempData["Success"] = "Đã lưu nội dung XML hợp lệ thành tệp trung tâm App_Data/ThuVien.xml.";
        }
        else
        {
            TempData["Error"] = $"Từ chối ghi đè ThuVien.xml do vi phạm XSD:\n{string.Join("\n", errors)}";
        }
        return RedirectToAction(nameof(NhapXuat));
    }

    [HttpGet]
    public IActionResult TaiThuVienXml()
    {
        var xml = _xmlService.ReadRawXml();
        return File(Encoding.UTF8.GetBytes(xml), "application/xml; charset=utf-8", "ThuVien.xml");
    }

    [HttpGet]
    public IActionResult TaiThuVienXsd()
    {
        var xsd = System.IO.File.ReadAllText(_xmlService.XsdFilePath, Encoding.UTF8);
        return File(Encoding.UTF8.GetBytes(xsd), "application/xml; charset=utf-8", "ThuVien.xsd");
    }

    [HttpGet]
    public IActionResult TaiMauLoiXsd()
    {
        var sample = _xmlService.GenerateInvalidSampleXml();
        return File(Encoding.UTF8.GetBytes(sample), "application/xml; charset=utf-8", "Sach_Import_Test.xml");
    }
}
