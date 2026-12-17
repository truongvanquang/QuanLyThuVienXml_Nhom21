using Microsoft.AspNetCore.Mvc;
using QuanLyThuVienXml.Services;

namespace QuanLyThuVienXml.Controllers;

public class TimKiemController : Controller
{
    private readonly XmlThuVienService _xmlService;

    public TimKiemController(XmlThuVienService xmlService)
    {
        _xmlService = xmlService;
    }

    [HttpGet]
    public IActionResult LiveSearch()
    {
        ViewBag.TongDauSach = _xmlService.GetAllSach().Count;
        return View();
    }
}
