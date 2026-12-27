namespace QuanLyNhanSu.Models;

/// <summary>Các tham số tính lương, đọc từ mục TinhLuong trong appsettings.json.</summary>
public class ThamSoLuong
{
    public decimal TyLeBaoHiem { get; set; } = 0.105m;
    public decimal TranLuongBaoHiem { get; set; } = 50_600_000m;
    public decimal HeSoNgayThuong { get; set; } = 1.5m;
    public decimal HeSoNgayNghi { get; set; } = 2.0m;
    public decimal HeSoNgayLe { get; set; } = 3.0m;
    public decimal TyLeKhauTruToiDa { get; set; } = 0.3m;
}

/// <summary>Dữ liệu cần để tính lương một nhân viên trong một tháng.</summary>
public class DauVaoLuong
{
    public int Thang { get; init; }
    public int Nam { get; init; }
    public decimal LuongCoBan { get; init; }
    public decimal PhuCap { get; init; }
    public DateTime NgayVaoLam { get; init; }
    public DateTime? NgayNghiViec { get; init; }
    public IReadOnlyDictionary<DateTime, ChamCong> ChamCong { get; init; } = new Dictionary<DateTime, ChamCong>();
    public IReadOnlySet<DateTime> NgayPhep { get; init; } = new HashSet<DateTime>();
    public IReadOnlySet<DateTime> NgayLe { get; init; } = new HashSet<DateTime>();
    public decimal Thuong { get; init; }
    public decimal KhauTru { get; init; }
}

public class KetQuaLuong
{
    public int CongChuan { get; set; }
    public decimal CongLam { get; set; }
    public decimal CongPhep { get; set; }
    public decimal CongLe { get; set; }
    public decimal GioLamThem { get; set; }
    public decimal LuongCong { get; set; }
    public decimal PhuCap { get; set; }
    public decimal TienLamThem { get; set; }
    public decimal Thuong { get; set; }
    public decimal BaoHiem { get; set; }
    public decimal KhauTru { get; set; }
    public decimal KhauTruConLai { get; set; }
    public decimal ThucLinh { get; set; }

    public decimal CongHuongLuong => CongLam + CongPhep + CongLe;
    public decimal TongThuNhap => LuongCong + PhuCap + TienLamThem + Thuong;
}
