namespace QuanLyThuVienXml.Models;

public class DocGia
{
    public string MaDocGia { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public DateTime NgaySinh { get; set; } = new(2005, 1, 1);
    public string Email { get; set; } = string.Empty;
    public string DienThoai { get; set; } = string.Empty;
    public DateTime NgayCapThe { get; set; } = DateTime.Today;
    public DateTime HanThe { get; set; } = DateTime.Today.AddMonths(12);

    public bool IsHetHan => HanThe.Date < DateTime.Today;
    public string TrangThaiThe => IsHetHan ? "Hết hạn thẻ" : "Còn hiệu lực";
}
