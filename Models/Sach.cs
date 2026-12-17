namespace QuanLyThuVienXml.Models;

public class Sach
{
    public string MaSach { get; set; } = string.Empty;
    public string MaTheLoai { get; set; } = string.Empty;
    public string TenTheLoai { get; set; } = string.Empty;
    public string TenSach { get; set; } = string.Empty;
    public string TacGia { get; set; } = string.Empty;
    public string NhaXuatBan { get; set; } = string.Empty;
    public int NamXB { get; set; } = 2025;
    public string ISBN { get; set; } = string.Empty;
    public decimal DonGia { get; set; }
    public int SoLuongTon { get; set; }

    public bool IsSapHet => SoLuongTon < 5;
    public string TrangThaiKho => IsSapHet
        ? "Sắp hết sách (Cần nhập thêm)"
        : "Sẵn sàng phục vụ";
}
