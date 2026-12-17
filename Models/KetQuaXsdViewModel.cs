namespace QuanLyThuVienXml.Models;

public class KetQuaXsdViewModel
{
    public bool HopLe { get; set; }
    public string ThongBao { get; set; } = string.Empty;
    public List<string> DanhSachLoi { get; set; } = new();
    public string TenTep { get; set; } = "ThuVien.xml";
    public string NoiDungXml { get; set; } = string.Empty;
    public bool DaKiemTraTepTaiLen { get; set; }
    public bool SqlKetNoiDuoc { get; set; }
    public string ThongBaoSql { get; set; } = string.Empty;
    public string? KetQuaDongBo { get; set; }
    public bool DongBoThanhCong { get; set; }
}

public class LoginViewModel
{
    public string TaiKhoan { get; set; } = "admin.quang@ute.udn.vn";
    public string MatKhau { get; set; } = "123456";
    public string VaiTro { get; set; } = "Admin";
    public bool XsdHopLe { get; set; }
    public string ThongBaoXsd { get; set; } = string.Empty;
    public List<string> DanhSachLoiXsd { get; set; } = new();
    public string? ReturnUrl { get; set; }
}
