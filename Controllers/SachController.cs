using Microsoft.AspNetCore.Mvc;
using QuanLyThuVienXml.Models;
using QuanLyThuVienXml.Services;

namespace QuanLyThuVienXml.Controllers;

public class SachController : Controller
{
    private readonly XmlThuVienService _xmlService;

    public SachController(XmlThuVienService xmlService)
    {
        _xmlService = xmlService;
    }

    [HttpGet]
    public IActionResult QuanLyXml(string? editId = null, string? maTheLoai = null)
    {
        var dsSach = _xmlService.GetAllSach();
        var dsTheLoai = _xmlService.GetAllTheLoai();

        if (!string.IsNullOrWhiteSpace(maTheLoai))
        {
            dsSach = dsSach.Where(s => s.MaTheLoai == maTheLoai).ToList();
        }

        ViewBag.DanhSachTheLoai = dsTheLoai;
        ViewBag.LocTheLoai = maTheLoai ?? string.Empty;
        ViewBag.NextMaSach = _xmlService.GenerateNextMaSach();
        ViewBag.EditingSach = !string.IsNullOrWhiteSpace(editId)
            ? _xmlService.GetSachById(editId)
            : null;
        ViewBag.XsdStatus = _xmlService.ValidateCurrentFile();

        return View(dsSach);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ThemSach(Sach model)
    {
        var (ok, errors) = _xmlService.AddSach(model);
        if (ok)
        {
            TempData["Success"] = $"Đã thêm đầu sách {model.MaSach} — \"{model.TenSach}\" vào ThuVien.xml (đạt chuẩn XSD).";
        }
        else
        {
            TempData["Error"] = $"Thêm sách thất bại do vi phạm ThuVien.xsd:\n{string.Join("\n", errors)}";
        }
        return RedirectToAction(nameof(QuanLyXml));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult SuaSach(Sach model)
    {
        var (ok, errors) = _xmlService.UpdateSach(model);
        if (ok)
        {
            TempData["Success"] = $"Đã cập nhật đầu sách {model.MaSach} thành công (đạt chuẩn XSD).";
        }
        else
        {
            TempData["Error"] = $"Cập nhật sách thất bại do vi phạm ThuVien.xsd:\n{string.Join("\n", errors)}";
        }
        return RedirectToAction(nameof(QuanLyXml));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult XoaSach(string maSach)
    {
        var (ok, errors) = _xmlService.DeleteSach(maSach);
        if (ok)
        {
            TempData["Success"] = $"Đã xóa đầu sách {maSach} khỏi ThuVien.xml.";
        }
        else
        {
            TempData["Error"] = $"Không thể xóa đầu sách {maSach} (ràng buộc khóa ngoại xs:keyref trong ThuVien.xsd):\n{string.Join("\n", errors)}";
        }
        return RedirectToAction(nameof(QuanLyXml));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ThemTheLoai(TheLoai model)
    {
        var (ok, errors) = _xmlService.AddTheLoai(model);
        if (ok)
        {
            TempData["Success"] = $"Đã thêm thể loại {model.MaTheLoai} — {model.TenTheLoai}.";
        }
        else
        {
            TempData["Error"] = $"Thêm thể loại thất bại do vi phạm ThuVien.xsd:\n{string.Join("\n", errors)}";
        }
        return RedirectToAction(nameof(QuanLyXml));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult XoaTheLoai(string maTheLoai)
    {
        var (ok, errors) = _xmlService.DeleteTheLoai(maTheLoai);
        if (ok)
        {
            TempData["Success"] = $"Đã xóa thể loại {maTheLoai}.";
        }
        else
        {
            TempData["Error"] = $"Không thể xóa thể loại {maTheLoai} (đang được tham chiếu bởi FK_Sach_TheLoai):\n{string.Join("\n", errors)}";
        }
        return RedirectToAction(nameof(QuanLyXml));
    }
}
