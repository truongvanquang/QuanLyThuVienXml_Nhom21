using Microsoft.AspNetCore.Mvc;
using QuanLyThuVienXml.Models;
using QuanLyThuVienXml.Services;

namespace QuanLyThuVienXml.Controllers;

public class DocGiaController : Controller
{
    private readonly XmlThuVienService _xmlService;

    public DocGiaController(XmlThuVienService xmlService)
    {
        _xmlService = xmlService;
    }

    [HttpGet]
    public IActionResult DanhSach()
    {
        var dsDocGia = _xmlService.GetAllDocGia();
        ViewBag.NextMaDocGia = _xmlService.GenerateNextMaDocGia();
        return View(dsDocGia);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ThemDocGia(DocGia model)
    {
        var (ok, errors) = _xmlService.AddDocGia(model);
        if (ok)
        {
            TempData["Success"] = $"Đã thêm hồ sơ độc giả {model.MaDocGia} — {model.HoTen} vào ThuVien.xml.";
        }
        else
        {
            TempData["Error"] = $"Thêm độc giả thất bại do vi phạm ThuVien.xsd:\n{string.Join("\n", errors)}";
        }
        return RedirectToAction(nameof(DanhSach));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult GiaHanThe(string maDocGia, int soThang = 6)
    {
        var (ok, errors, hanMoi) = _xmlService.GiaHanThe(maDocGia, soThang);
        if (ok)
        {
            TempData["Success"] = $"Đã gia hạn thẻ độc giả {maDocGia} thêm +{soThang} tháng. Hạn thẻ mới: {hanMoi:dd/MM/yyyy}.";
        }
        else
        {
            TempData["Error"] = $"Gia hạn thẻ thất bại:\n{string.Join("\n", errors)}";
        }
        return RedirectToAction(nameof(DanhSach));
    }
}
