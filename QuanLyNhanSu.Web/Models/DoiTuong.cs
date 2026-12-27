using System.ComponentModel.DataAnnotations;

namespace QuanLyNhanSu.Models;

public class PhongBan
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Nhập mã phòng ban")]
    [RegularExpression("^[A-Z0-9]{2,10}$", ErrorMessage = "Mã gồm 2-10 chữ in hoa hoặc chữ số")]
    public string Ma { get; set; } = "";

    [Required(ErrorMessage = "Nhập tên phòng ban"), StringLength(100)]
    public string Ten { get; set; } = "";
    public int SoNhanVien { get; set; }
}

public class ChucVu
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Nhập tên chức vụ"), StringLength(100)]
    public string Ten { get; set; } = "";

    [Range(0, 1_000_000_000, ErrorMessage = "Phụ cấp không hợp lệ")]
    public decimal PhuCap { get; set; }
    public int SoNhanVien { get; set; }
}

public class NhanVien : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Nhập mã nhân viên")]
    [RegularExpression("^[A-Z0-9]{2,10}$", ErrorMessage = "Mã gồm 2-10 chữ in hoa hoặc chữ số")]
    public string MaNV { get; set; } = "";

    [Required(ErrorMessage = "Nhập họ tên"), StringLength(100)]
    public string HoTen { get; set; } = "";

    [RegularExpression("^(Nam|Nữ)$", ErrorMessage = "Chọn giới tính")]
    public string GioiTinh { get; set; } = "Nam";

    [DataType(DataType.Date)]
    public DateTime NgaySinh { get; set; } = new(2000, 1, 1);

    [Required(ErrorMessage = "Nhập số điện thoại")]
    [RegularExpression(@"^0\d{9}$", ErrorMessage = "Điện thoại gồm 10 chữ số, bắt đầu bằng 0")]
    public string DienThoai { get; set; } = "";

    [Required(ErrorMessage = "Nhập email"), StringLength(100)]
    [EmailAddress(ErrorMessage = "Email không đúng định dạng")]
    public string Email { get; set; } = "";

    [StringLength(200)]
    public string? DiaChi { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Chọn phòng ban")]
    public int PhongBanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Chọn chức vụ")]
    public int ChucVuId { get; set; }

    [DataType(DataType.Date)]
    public DateTime NgayVaoLam { get; set; } = DateTime.Today;

    [DataType(DataType.Date)]
    public DateTime? NgayNghiViec { get; set; }

    [Range(1_000_000, 1_000_000_000, ErrorMessage = "Lương cơ bản từ 1.000.000 đ")]
    public decimal LuongCoBan { get; set; }

    public string TenPhongBan { get; set; } = "";
    public string TenChucVu { get; set; } = "";
    public decimal PhuCap { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext ngu_canh)
    {
        if (NgaySinh.Year < 1900 || NgayVaoLam.Year > 2100 || NgayNghiViec?.Year > 2100)
            yield return new("Ngày không hợp lệ", [nameof(NgaySinh)]);
        else if (NgaySinh.AddYears(18) > NgayVaoLam)
            yield return new("Nhân viên phải đủ 18 tuổi khi vào làm", [nameof(NgaySinh)]);
        if (NgayNghiViec < NgayVaoLam)
            yield return new("Ngày nghỉ việc phải sau ngày vào làm", [nameof(NgayNghiViec)]);
    }
}

public class TaiKhoan
{
    public int Id { get; set; }
    public string TenDangNhap { get; set; } = "";
    public string MatKhauBam { get; set; } = "";
    public string VaiTro { get; set; } = VaiTroHeThong.NhanVien;
    public int? NhanVienId { get; set; }
    public string HoTen { get; set; } = "";
    public bool HoatDong { get; set; }
}

public static class VaiTroHeThong
{
    public const string QuanTri = "QuanTri", NhanSu = "NhanSu", NhanVien = "NhanVien";
    public const string QuanLy = QuanTri + "," + NhanSu;
}

public record NgayLe(DateTime Ngay, string Ten);

public class ChamCong
{
    public int NhanVienId { get; set; }
    public DateTime Ngay { get; set; }
    public DateTime GioVao { get; set; }
    public DateTime? GioRa { get; set; }
}

public class NghiPhep
{
    public const string PhepNam = "PhepNam", KhongLuong = "KhongLuong";
    public const string ChoDuyet = "ChoDuyet", DaDuyet = "DaDuyet", TuChoi = "TuChoi";

    public int Id { get; set; }
    public int NhanVienId { get; set; }

    [RegularExpression("^(PhepNam|KhongLuong)$", ErrorMessage = "Chọn loại nghỉ")]
    public string Loai { get; set; } = PhepNam;

    [DataType(DataType.Date)]
    public DateTime TuNgay { get; set; }

    [DataType(DataType.Date)]
    public DateTime DenNgay { get; set; }
    public int SoNgay { get; set; }

    [Required(ErrorMessage = "Nhập lý do"), StringLength(200)]
    public string LyDo { get; set; } = "";
    public string TrangThai { get; set; } = ChoDuyet;
    public DateTime NgayTao { get; set; }
    public string MaNV { get; set; } = "";
    public string HoTen { get; set; } = "";
}

public class ThuongKhauTru
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Chọn nhân viên")]
    public int NhanVienId { get; set; }

    [RegularExpression("^(Thuong|KhauTru)$", ErrorMessage = "Chọn loại")]
    public string Loai { get; set; } = "Thuong";

    [Range(typeof(DateTime), "2000-01-01", "2100-12-31", ErrorMessage = "Ngày không hợp lệ")]
    public DateTime Ngay { get; set; }

    [Range(1000, 1_000_000_000, ErrorMessage = "Số tiền từ 1.000 đ")]
    public decimal SoTien { get; set; }

    [Required(ErrorMessage = "Nhập lý do"), StringLength(200)]
    public string LyDo { get; set; } = "";
    public string MaNV { get; set; } = "";
    public string HoTen { get; set; } = "";
}

public class KyLuong
{
    public int Id { get; set; }
    public int Thang { get; set; }
    public int Nam { get; set; }
    public bool DaChot { get; set; }
    public DateTime NgayTinh { get; set; }
    public int SoNhanVien { get; set; }
    public decimal TongThucLinh { get; set; }
}

public class DongLuong
{
    public int NhanVienId { get; set; }
    public string MaNV { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string TenPhongBan { get; set; } = "";
    public string TenChucVu { get; set; } = "";
    public decimal LuongCoBan { get; set; }
    public KetQuaLuong KetQua { get; set; } = new();
}
