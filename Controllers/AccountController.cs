using Microsoft.AspNetCore.Mvc;
using QuanLyThuVienXml.Models;
using QuanLyThuVienXml.Services;

namespace QuanLyThuVienXml.Controllers;

public class AccountController : Controller
{
    private readonly XmlThuVienService _xmlService;

    public AccountController(XmlThuVienService xmlService)
    {
        _xmlService = xmlService;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        var xsdCheck = _xmlService.ValidateCurrentFile();
        var model = new LoginViewModel
        {
            TaiKhoan = HttpContext.Session.GetString("UserAccount") ?? "admin.quang@ute.udn.vn",
            VaiTro = HttpContext.Session.GetString("UserRole") ?? "Admin",
            XsdHopLe = xsdCheck.HopLe,
            ThongBaoXsd = xsdCheck.ThongBao,
            DanhSachLoiXsd = xsdCheck.DanhSachLoi,
            ReturnUrl = returnUrl
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Login(LoginViewModel model)
    {
        var taiKhoan = (model.TaiKhoan ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(taiKhoan))
        {
            TempData["Error"] = "Vui lòng nhập tài khoản hoặc mã độc giả.";
            return RedirectToAction(nameof(Login));
        }

        string displayName;
        string role = model.VaiTro;

        if (taiKhoan.Equals("admin.quang@ute.udn.vn", StringComparison.OrdinalIgnoreCase))
        {
            displayName = "Trương Văn Quang";
            role = "Admin";
        }
        else if (taiKhoan.Equals("thuthu.phi@ute.udn.vn", StringComparison.OrdinalIgnoreCase))
        {
            displayName = "Phạm Ngọc Phi";
            role = "Thủ thư / Bán hàng";
        }
        else if (taiKhoan.StartsWith("DG", StringComparison.OrdinalIgnoreCase))
        {
            var dg = _xmlService.GetAllDocGia()
                .FirstOrDefault(d => d.MaDocGia.Equals(taiKhoan, StringComparison.OrdinalIgnoreCase));
            displayName = dg != null ? $"{dg.HoTen} ({dg.MaDocGia})" : $"Hà Phước Bình ({taiKhoan.ToUpper()})";
            role = "Độc giả / Khách";
        }
        else
        {
            displayName = taiKhoan;
            if (string.IsNullOrWhiteSpace(role)) role = "Độc giả / Khách";
        }

        HttpContext.Session.SetString("UserAccount", taiKhoan);
        HttpContext.Session.SetString("UserDisplayName", displayName);
        HttpContext.Session.SetString("UserRole", role);

        TempData["Success"] = $"Đăng nhập thành công với tài khoản {displayName} — Vai trò: {role}.";

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return Redirect(model.ReturnUrl);

        return role == "Độc giả / Khách"
            ? RedirectToAction("LiveSearch", "TimKiem")
            : RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        TempData["Success"] = "Đã đăng xuất khỏi phiên làm việc.";
        return RedirectToAction(nameof(Login));
    }
}
