using System.Globalization;

namespace QuanLyNhanSu.Models;

/// <summary>Định dạng hiển thị kiểu Việt Nam.</summary>
public static class DinhDang
{
    private static readonly NumberFormatInfo So_ = new()
    { NumberGroupSeparator = ".", NumberDecimalSeparator = ",", NegativeSign = "-" };

    public static string Tien(decimal v) => v.ToString("#,##0", So_);
    public static string So(decimal v) => v.ToString("0.#", So_);
    public static string Ngay(DateTime d) => d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
    public static string Nhap(DateTime? d) => d?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "";

    public static string VaiTro(string v) => v switch
    { VaiTroHeThong.QuanTri => "Quản trị", VaiTroHeThong.NhanSu => "Nhân sự", _ => "Nhân viên" };

    public static string TrangThai(string v) => v switch
    { NghiPhep.ChoDuyet => "Chờ duyệt", NghiPhep.DaDuyet => "Đã duyệt", _ => "Từ chối" };

    public static string LoaiNghi(string v) => v == NghiPhep.PhepNam ? "Phép năm" : "Không lương";
}
