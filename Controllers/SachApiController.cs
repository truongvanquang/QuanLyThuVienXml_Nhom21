using System.Text;
using Microsoft.AspNetCore.Mvc;
using QuanLyThuVienXml.Services;

namespace QuanLyThuVienXml.Controllers;

[ApiController]
[Route("api/sach")]
public class SachApiController : ControllerBase
{
    private readonly XmlThuVienService _xmlService;

    public SachApiController(XmlThuVienService xmlService)
    {
        _xmlService = xmlService;
    }

    /// <summary>
    /// BR05: Web API trả về danh sách đầu sách lọc theo từ khóa dạng application/xml
    /// GET /api/sach/search-xml?q=...
    /// </summary>
    [HttpGet("search-xml")]
    public IActionResult SearchXml([FromQuery] string? q = "")
    {
        var xml = _xmlService.SearchSachAsXml(q);
        return Content(xml, "application/xml", Encoding.UTF8);
    }

    /// <summary>
    /// BR05: Thực thi biểu thức XPath (XP01..XP06 hoặc tùy biến) trên App_Data/ThuVien.xml
    /// GET /api/sach/xpath?expr=...
    /// </summary>
    [HttpGet("xpath")]
    public IActionResult ExecuteXPath([FromQuery] string expr)
    {
        var (success, resultType, count, formattedXml, items, error) = _xmlService.ExecuteXPath(expr);
        if (!success)
        {
            return BadRequest(new
            {
                success = false,
                error = error ?? "Biểu thức XPath không hợp lệ."
            });
        }

        return Ok(new
        {
            success = true,
            expression = expr,
            resultType,
            count,
            formattedXml,
            items
        });
    }
}
