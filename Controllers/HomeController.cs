using Microsoft.AspNetCore.Mvc;
using QuanLyThuVienXml.Services;

namespace QuanLyThuVienXml.Controllers;

public class HomeController : Controller
{
    private readonly XmlThuVienService _xmlService;
    private readonly DongBoSqlXmlService _sqlService;

    public HomeController(XmlThuVienService xmlService, DongBoSqlXmlService sqlService)
    {
        _xmlService = xmlService;
        _sqlService = sqlService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var xsltHtml = _xmlService.TransformWithXslt("home");
        var xsdStatus = _xmlService.ValidateCurrentFile();
        var (sqlOk, sqlMsg) = await _sqlService.KiemTraKetNoiSqlAsync();

        ViewBag.XsltDashboardHtml = xsltHtml;
        ViewBag.XsdHopLe = xsdStatus.HopLe;
        ViewBag.XsdThongBao = xsdStatus.ThongBao;
        ViewBag.SqlKetNoi = sqlOk;
        ViewBag.SqlThongBao = sqlMsg;

        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View();
    }
}
