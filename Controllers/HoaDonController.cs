using System.Text;
using Microsoft.AspNetCore.Mvc;
using QuanLyThuVienXml.Services;

namespace QuanLyThuVienXml.Controllers;

public class HoaDonController : Controller
{
    private readonly XmlThuVienService _xmlService;

    public HoaDonController(XmlThuVienService xmlService)
    {
        _xmlService = xmlService;
    }

    [HttpGet]
    public IActionResult BanSachXslt(string? maHoaDon = null)
    {
        var dsHoaDon = _xmlService.GetAllHoaDon();
        var selectedMaHd = !string.IsNullOrWhiteSpace(maHoaDon)
            ? maHoaDon
            : dsHoaDon.FirstOrDefault()?.MaHoaDon;

        ViewBag.DanhSachDocGia = _xmlService.GetAllDocGia();
        ViewBag.DanhSachSach = _xmlService.GetAllSach();
        ViewBag.NextMaHoaDon = _xmlService.GenerateNextMaHoaDon();
        ViewBag.SelectedMaHoaDon = selectedMaHd;

        if (!string.IsNullOrWhiteSpace(selectedMaHd))
        {
            ViewBag.InvoiceHtml = _xmlService.TransformWithXslt("invoice", selectedMaHd);
        }

        return View(dsHoaDon);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult LapHoaDon(
        string? maDocGia,
        string? ghiChu,
        List<string> maSachList,
        List<int> soLuongList)
    {
        var items = new List<(string MaSach, int SoLuong)>();
        if (maSachList != null && soLuongList != null)
        {
            for (int i = 0; i < Math.Min(maSachList.Count, soLuongList.Count); i++)
            {
                if (!string.IsNullOrWhiteSpace(maSachList[i]) && soLuongList[i] > 0)
                {
                    items.Add((maSachList[i], soLuongList[i]));
                }
            }
        }

        var (ok, maHd, msg, errors) = _xmlService.LapHoaDonBanSach(maDocGia, ghiChu, items);
        if (ok)
        {
            TempData["Success"] = msg;
            return RedirectToAction(nameof(BanSachXslt), new { maHoaDon = maHd });
        }

        TempData["Error"] = errors.Count > 0 ? $"{msg}\n{string.Join("\n", errors)}" : msg;
        return RedirectToAction(nameof(BanSachXslt));
    }

    [HttpGet]
    public IActionResult TaiXmlHoaDon(string maHoaDon)
    {
        var xml = _xmlService.ExportSingleHoaDonXml(maHoaDon);
        if (xml == null)
        {
            TempData["Error"] = $"Không tìm thấy hóa đơn '{maHoaDon}'.";
            return RedirectToAction(nameof(BanSachXslt));
        }

        var bytes = Encoding.UTF8.GetBytes(xml);
        return File(bytes, "application/xml; charset=utf-8", $"{maHoaDon}.xml");
    }
}
