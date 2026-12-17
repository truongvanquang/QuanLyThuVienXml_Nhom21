namespace QuanLyThuVienXml.Models;

public class HoaDon
{
    public string MaHoaDon { get; set; } = string.Empty;
    public string? MaDocGia { get; set; }
    public string TenKhachHang { get; set; } = "Khách vãng lai";
    public DateTime NgayLap { get; set; } = DateTime.Now;
    public decimal TongTien { get; set; }
    public string? GhiChu { get; set; }
    public List<MucMua> ChiTietHoaDon { get; set; } = new();

    public int TongSoCuon => ChiTietHoaDon.Sum(x => x.SoLuong);
}
