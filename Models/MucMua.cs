namespace QuanLyThuVienXml.Models;

public class MucMua
{
    public string MaSach { get; set; } = string.Empty;
    public string TenSach { get; set; } = string.Empty;
    public int SoLuong { get; set; } = 1;
    public decimal DonGiaBan { get; set; }
    public decimal ThanhTien => SoLuong * DonGiaBan;
}
