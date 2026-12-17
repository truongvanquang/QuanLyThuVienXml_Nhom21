<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0"
                xmlns:xsl="http://www.w3.org/1999/XSL/Transform"
                xmlns:tv="http://ute.udn.vn/xml/QuanLyThuVien"
                exclude-result-prefixes="tv">

  <xsl:output method="html" encoding="utf-8" indent="yes" omit-xml-declaration="yes" />

  <xsl:param name="mode" select="'home'" />
  <xsl:param name="maHoaDon" select="''" />

  <xsl:template match="/tv:QuanLyThuVien">
    <xsl:choose>
      <xsl:when test="$mode = 'invoice'">
        <xsl:call-template name="RenderInvoice" />
      </xsl:when>
      <xsl:otherwise>
        <xsl:call-template name="RenderHomeDashboard" />
      </xsl:otherwise>
    </xsl:choose>
  </xsl:template>

  <!-- ====================================================================== -->
  <!-- CHẾ ĐỘ 1: TRANG CHỦ KPI & DANH MỤC ĐẦU SÁCH TỪ ThuVien.xml             -->
  <!-- ====================================================================== -->
  <xsl:template name="RenderHomeDashboard">
    <xsl:variable name="tongDauSach" select="count(tv:DanhSachSach/tv:Sach)" />
    <xsl:variable name="tongTonKho" select="sum(tv:DanhSachSach/tv:Sach/tv:SoLuongTon)" />
    <xsl:variable name="sachSapHet" select="count(tv:DanhSachSach/tv:Sach[tv:SoLuongTon &lt; 5])" />
    <xsl:variable name="tongDocGia" select="count(tv:DanhSachDocGia/tv:DocGia)" />
    <xsl:variable name="phieuQuaHan" select="count(tv:DanhSachPhieuMuon/tv:PhieuMuon[tv:TrangThai = 'Quá hạn'])" />
    <xsl:variable name="phieuDangMuon" select="count(tv:DanhSachPhieuMuon/tv:PhieuMuon[tv:TrangThai != 'Đã trả'])" />
    <xsl:variable name="tongTienPhat" select="sum(tv:DanhSachPhieuMuon/tv:PhieuMuon/tv:TienPhat)" />
    <xsl:variable name="tongDoanhThu" select="sum(tv:DanhSachHoaDon/tv:HoaDon/tv:TongTien)" />
    <xsl:variable name="tongHoaDon" select="count(tv:DanhSachHoaDon/tv:HoaDon)" />

    <div class="kpi-grid">
      <div class="kpi-card kpi-navy">
        <div class="kpi-label">Đầu sách &amp; Tồn kho</div>
        <div class="kpi-value">
          <xsl:value-of select="$tongDauSach" /> đầu sách
        </div>
        <div class="kpi-sub">
          Tổng tồn kho: <strong><xsl:value-of select="$tongTonKho" /></strong> cuốn • <xsl:value-of select="count(tv:DanhSachTheLoai/tv:TheLoai)" /> thể loại
        </div>
      </div>

      <div class="kpi-card kpi-danger">
        <div class="kpi-label">Cảnh báo tồn kho (BR02)</div>
        <div class="kpi-value">
          <xsl:value-of select="$sachSapHet" /> đầu sách
        </div>
        <div class="kpi-sub">
          Sắp hết sách (&lt; 5 cuốn):
          <strong>
            <xsl:for-each select="tv:DanhSachSach/tv:Sach[tv:SoLuongTon &lt; 5]">
              <xsl:if test="position() &gt; 1">, </xsl:if>
              <xsl:value-of select="@MaSach" />
            </xsl:for-each>
          </strong>
        </div>
      </div>

      <div class="kpi-card kpi-warning">
        <div class="kpi-label">Phiếu quá hạn &amp; Tiền phạt</div>
        <div class="kpi-value">
          <xsl:value-of select="$phieuQuaHan" /> phiếu quá hạn
        </div>
        <div class="kpi-sub">
          <xsl:if test="$phieuQuaHan &gt; 0">
            Mã:
            <strong>
              <xsl:for-each select="tv:DanhSachPhieuMuon/tv:PhieuMuon[tv:TrangThai = 'Quá hạn']">
                <xsl:if test="position() &gt; 1">, </xsl:if>
                <xsl:value-of select="@MaPhieuMuon" />
              </xsl:for-each>
            </strong> •
          </xsl:if>
          Tiền phạt: <strong><xsl:value-of select="format-number($tongTienPhat, '#,##0')" /> đ</strong> (<xsl:value-of select="$phieuDangMuon" /> phiếu mở)
        </div>
      </div>

      <div class="kpi-card kpi-success">
        <div class="kpi-label">Doanh thu bán sách</div>
        <div class="kpi-value">
          <xsl:value-of select="format-number($tongDoanhThu, '#,##0')" /> đ
        </div>
        <div class="kpi-sub">
          Từ <strong><xsl:value-of select="$tongHoaDon" /></strong> hóa đơn XML • <xsl:value-of select="$tongDocGia" /> độc giả
        </div>
      </div>
    </div>

    <div class="card">
      <div class="card-header">
        <div>
          <h2 class="card-title">Danh mục Đầu sách (Kết xuất trực tiếp từ ThuVien.xml qua ThuVien.xsl)</h2>
          <p class="card-subtitle">Biến đổi phía máy chủ bằng XslCompiledTransform • Áp dụng tự động quy tắc cảnh báo tồn kho BR02</p>
        </div>
        <span class="badge badge-navy">XSLT 1.0 • XPath</span>
      </div>

      <div class="table-responsive">
        <table class="data-table">
          <thead>
            <tr>
              <th>Mã sách</th>
              <th>Tên sách &amp; ISBN</th>
              <th>Thể loại</th>
              <th>Tác giả / NXB</th>
              <th class="text-right">Đơn giá</th>
              <th class="text-center">Tồn kho</th>
              <th>Trạng thái kho (BR02)</th>
            </tr>
          </thead>
          <tbody>
            <xsl:for-each select="tv:DanhSachSach/tv:Sach">
              <xsl:variable name="maTl" select="@MaTheLoai" />
              <xsl:variable name="tenTl" select="/tv:QuanLyThuVien/tv:DanhSachTheLoai/tv:TheLoai[@MaTheLoai = $maTl]/tv:TenTheLoai" />
              <tr>
                <td>
                  <span class="code-pill"><xsl:value-of select="@MaSach" /></span>
                </td>
                <td>
                  <div class="book-title"><xsl:value-of select="tv:TenSach" /></div>
                  <div class="book-meta">ISBN: <xsl:value-of select="tv:ISBN" /> • Năm XB: <xsl:value-of select="tv:NamXB" /></div>
                </td>
                <td>
                  <span class="badge badge-soft"><xsl:value-of select="$maTl" /> — <xsl:value-of select="$tenTl" /></span>
                </td>
                <td>
                  <div><xsl:value-of select="tv:TacGia" /></div>
                  <div class="book-meta"><xsl:value-of select="tv:NhaXuatBan" /></div>
                </td>
                <td class="text-right fw-bold">
                  <xsl:value-of select="format-number(tv:DonGia, '#,##0')" /> đ
                </td>
                <td class="text-center">
                  <xsl:choose>
                    <xsl:when test="tv:SoLuongTon &lt; 5">
                      <span class="stock-num stock-low"><xsl:value-of select="tv:SoLuongTon" /></span>
                    </xsl:when>
                    <xsl:otherwise>
                      <span class="stock-num stock-ok"><xsl:value-of select="tv:SoLuongTon" /></span>
                    </xsl:otherwise>
                  </xsl:choose>
                </td>
                <td>
                  <xsl:choose>
                    <xsl:when test="tv:SoLuongTon &lt; 5">
                      <span class="badge badge-danger">Sắp hết sách (Cần nhập thêm)</span>
                    </xsl:when>
                    <xsl:otherwise>
                      <span class="badge badge-success">Sẵn sàng phục vụ</span>
                    </xsl:otherwise>
                  </xsl:choose>
                </td>
              </tr>
            </xsl:for-each>
          </tbody>
        </table>
      </div>
    </div>
  </xsl:template>

  <!-- ====================================================================== -->
  <!-- CHẾ ĐỘ 2: HÓA ĐƠN BÁN SÁCH CHUẨN IN ẤN (BR04)                          -->
  <!-- ====================================================================== -->
  <xsl:template name="RenderInvoice">
    <xsl:variable name="hd" select="tv:DanhSachHoaDon/tv:HoaDon[@MaHoaDon = $maHoaDon]" />
    <xsl:choose>
      <xsl:when test="not($hd)">
        <div class="alert alert-warning">
          Không tìm thấy hóa đơn mã <strong><xsl:value-of select="$maHoaDon" /></strong> trong ThuVien.xml.
        </div>
      </xsl:when>
      <xsl:otherwise>
        <xsl:variable name="maDg" select="$hd/@MaDocGia" />
        <xsl:variable name="dg" select="/tv:QuanLyThuVien/tv:DanhSachDocGia/tv:DocGia[@MaDocGia = $maDg]" />

        <div class="invoice-paper" id="printableInvoice">
          <div class="invoice-top">
            <div>
              <div class="invoice-org">TRƯỜNG ĐH SƯ PHẠM KỸ THUẬT — ĐH ĐÀ NẴNG</div>
              <div class="invoice-unit">UTE LIBRARY &amp; STORE — HỆ THỐNG THƯ VIỆN &amp; BÁN SÁCH</div>
              <div class="invoice-addr">48 Cao Thắng, Hải Châu, Đà Nẵng • Lớp 126CNX01 (Nhóm STT 21)</div>
            </div>
            <div class="invoice-code-box">
              <div class="invoice-code-label">MÃ HÓA ĐƠN</div>
              <div class="invoice-code-val"><xsl:value-of select="$hd/@MaHoaDon" /></div>
              <div class="invoice-date">Ngày lập: <xsl:value-of select="translate($hd/tv:NgayLap, 'T', ' ')" /></div>
            </div>
          </div>

          <h2 class="invoice-heading">HÓA ĐƠN BÁN SÁCH TRỰC TUYẾN</h2>

          <div class="invoice-customer">
            <div>
              <strong>Khách hàng / Độc giả: </strong>
              <xsl:choose>
                <xsl:when test="$dg">
                  <xsl:value-of select="$dg/tv:HoTen" /> (<xsl:value-of select="$dg/@MaDocGia" />)
                </xsl:when>
                <xsl:otherwise>Khách vãng lai</xsl:otherwise>
              </xsl:choose>
            </div>
            <xsl:if test="$dg">
              <div>
                <strong>Email / Điện thoại: </strong>
                <xsl:value-of select="$dg/tv:Email" /> • <xsl:value-of select="$dg/tv:DienThoai" />
              </div>
            </xsl:if>
            <div>
              <strong>Ghi chú đơn hàng: </strong>
              <xsl:value-of select="$hd/tv:GhiChu" />
            </div>
          </div>

          <table class="invoice-table">
            <thead>
              <tr>
                <th class="text-center" style="width: 55px;">STT</th>
                <th style="width: 95px;">Mã sách</th>
                <th>Tên đầu sách</th>
                <th class="text-center" style="width: 85px;">Số lượng</th>
                <th class="text-right" style="width: 130px;">Đơn giá bán</th>
                <th class="text-right" style="width: 145px;">Thành tiền</th>
              </tr>
            </thead>
            <tbody>
              <xsl:for-each select="$hd/tv:ChiTietHoaDon/tv:MucMua">
                <xsl:variable name="maS" select="@MaSach" />
                <xsl:variable name="sach" select="/tv:QuanLyThuVien/tv:DanhSachSach/tv:Sach[@MaSach = $maS]" />
                <tr>
                  <td class="text-center"><xsl:value-of select="position()" /></td>
                  <td><strong><xsl:value-of select="$maS" /></strong></td>
                  <td>
                    <xsl:choose>
                      <xsl:when test="$sach">
                        <xsl:value-of select="$sach/tv:TenSach" />
                      </xsl:when>
                      <xsl:otherwise><xsl:value-of select="$maS" /></xsl:otherwise>
                    </xsl:choose>
                  </td>
                  <td class="text-center"><xsl:value-of select="tv:SoLuong" /></td>
                  <td class="text-right"><xsl:value-of select="format-number(tv:DonGiaBan, '#,##0')" /> đ</td>
                  <td class="text-right fw-bold">
                    <xsl:value-of select="format-number(tv:SoLuong * tv:DonGiaBan, '#,##0')" /> đ
                  </td>
                </tr>
              </xsl:for-each>
            </tbody>
            <tfoot>
              <tr>
                <td colspan="5" class="text-right invoice-total-label">TỔNG CỘNG THANH TOÁN</td>
                <td class="text-right invoice-total-val">
                  <xsl:value-of select="format-number($hd/tv:TongTien, '#,##0')" /> VNĐ
                </td>
              </tr>
            </tfoot>
          </table>

          <div class="invoice-signatures">
            <div class="sig-col">
              <div class="sig-title">KHÁCH HÀNG</div>
              <div class="sig-note">(Ký và ghi rõ họ tên)</div>
            </div>
            <div class="sig-col">
              <div class="sig-title">THỦ THƯ / BÁN HÀNG</div>
              <div class="sig-note">(Ký, đóng dấu UTE Store)</div>
            </div>
          </div>

          <div class="invoice-footer-note">
            Chứng từ điện tử được kết xuất tự động từ <code>ThuVien.xml</code> qua <code>ThuVien.xsl</code> bằng <code>XslCompiledTransform</code> (ASP.NET Core 8).
          </div>
        </div>
      </xsl:otherwise>
    </xsl:choose>
  </xsl:template>
</xsl:stylesheet>
