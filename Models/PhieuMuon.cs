namespace QuanLyThuVienXml.Models;

public class PhieuMuon
{
    public string MaPhieuMuon { get; set; } = string.Empty;
    public string MaDocGia { get; set; } = string.Empty;
    public string TenDocGia { get; set; } = string.Empty;
    public DateTime NgayMuon { get; set; } = DateTime.Today;
    public DateTime NgayHenTra { get; set; } = DateTime.Today.AddDays(14);
    public DateTime? NgayTraThucTe { get; set; }
    public string TrangThai { get; set; } = "Đang mượn";
    public decimal TienPhat { get; set; }
    public List<MucMuon> ChiTietMuon { get; set; } = new();

    public int TongSoCuon => ChiTietMuon.Sum(x => x.SoLuong);
}
