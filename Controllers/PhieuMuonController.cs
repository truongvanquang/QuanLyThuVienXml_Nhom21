using Microsoft.AspNetCore.Mvc;
using QuanLyThuVienXml.Services;

namespace QuanLyThuVienXml.Controllers;

public class PhieuMuonController : Controller
{
    private readonly XmlThuVienService _xmlService;

    public PhieuMuonController(XmlThuVienService xmlService)
    {
        _xmlService = xmlService;
    }

    [HttpGet]
    public IActionResult MuonTra()
    {
        var dsPhieu = _xmlService.GetAllPhieuMuon();
        ViewBag.DanhSachDocGia = _xmlService.GetAllDocGia();
        ViewBag.DanhSachSach = _xmlService.GetAllSach();
        ViewBag.NextMaPhieu = _xmlService.GenerateNextMaPhieuMuon();
        return View(dsPhieu);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult LapPhieuMuon(
        string maDocGia,
        DateTime ngayMuon,
        DateTime ngayHenTra,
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

        var (ok, msg, errors) = _xmlService.LapPhieuMuon(maDocGia, ngayMuon, ngayHenTra, items);
        if (ok)
        {
            TempData["Success"] = msg;
        }
        else
        {
            TempData["Error"] = errors.Count > 0 ? $"{msg}\n{string.Join("\n", errors)}" : msg;
        }

        return RedirectToAction(nameof(MuonTra));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult TraSach(string maPhieuMuon, DateTime? ngayTraThucTe, string? tinhTrangKhiTra)
    {
        var ngayTra = ngayTraThucTe ?? DateTime.Today;
        var (ok, msg, _, _, errors) = _xmlService.TraSachVaTinhPhat(maPhieuMuon, ngayTra, tinhTrangKhiTra);
        if (ok)
        {
            TempData["Success"] = msg;
        }
        else
        {
            TempData["Error"] = errors.Count > 0 ? $"{msg}\n{string.Join("\n", errors)}" : msg;
        }

        return RedirectToAction(nameof(MuonTra));
    }
}
