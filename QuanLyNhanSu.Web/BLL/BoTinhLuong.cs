using QuanLyNhanSu.Models;

namespace QuanLyNhanSu.BLL;

/// <summary>Quy tắc tính công và tính lương. Không truy cập cơ sở dữ liệu nên kiểm thử độc lập được.</summary>
public static class BoTinhLuong
{
    public static bool CuoiTuan(DateTime d) => d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;

    /// <summary>Số ngày công chuẩn: các ngày từ thứ Hai đến thứ Sáu, kể cả ngày lễ hưởng lương.</summary>
    public static int CongChuan(int thang, int nam) => CacNgay(thang, nam).Count(d => !CuoiTuan(d));

    public static IEnumerable<DateTime> CacNgay(int thang, int nam) =>
        Enumerable.Range(1, DateTime.DaysInMonth(nam, thang)).Select(n => new DateTime(nam, thang, n));

    /// <summary>
    /// Đổi giờ vào, giờ ra thành công và giờ làm thêm.
    /// Trừ 1 giờ nghỉ trưa nếu có mặt trên 5 giờ.
    /// Ngày nghỉ: toàn bộ giờ làm được tính là làm thêm.
    /// </summary>
    public static (decimal Cong, decimal GioLamThem) TinhCong(
        DateTime vao, DateTime? ra, bool ngayNghi)
    {
        if (ra is null || ra <= vao) return (0, 0);
        var gio = (decimal)(ra.Value - vao).TotalHours;
        if (gio > 5) gio -= 1;
        if (ngayNghi) return (0, LamTronNuaGio(gio));
        var cong = gio >= 7.5m ? 1m : gio >= 3.5m ? 0.5m : 0m;
        return (cong, LamTronNuaGio(Math.Max(0, gio - 8)));
    }

    private static decimal LamTronNuaGio(decimal gio) => Math.Floor(gio * 2) / 2;

    public static KetQuaLuong Tinh(DauVaoLuong v, ThamSoLuong ts)
    {
        var kq = new KetQuaLuong
        {
            CongChuan = CongChuan(v.Thang, v.Nam), Thuong = v.Thuong
        };
        var luongNgay = v.LuongCoBan / kq.CongChuan;
        decimal gioQuyDoi = 0;                          // giờ làm thêm đã nhân hệ số

        foreach (var ngay in CacNgay(v.Thang, v.Nam))
        {
            if (ngay < v.NgayVaoLam || ngay > v.NgayNghiViec) continue;
            var cuoiTuan = CuoiTuan(ngay);
            var le = v.NgayLe.Contains(ngay);
            var (cong, lamThem) = v.ChamCong.TryGetValue(ngay, out var cc)
                ? TinhCong(cc.GioVao, cc.GioRa, cuoiTuan || le) : (0m, 0m);

            kq.GioLamThem += lamThem;
            gioQuyDoi += lamThem * (le ? ts.HeSoNgayLe
                : cuoiTuan ? ts.HeSoNgayNghi : ts.HeSoNgayThuong);
            if (cuoiTuan) continue;
            if (le) { kq.CongLe += 1; continue; }
            kq.CongLam += cong;
            // Phép bù phần còn thiếu, nên mỗi ngày không quá một công
            if (v.NgayPhep.Contains(ngay)) kq.CongPhep += 1 - cong;
        }

        kq.LuongCong = LamTron(luongNgay * kq.CongHuongLuong);
        kq.PhuCap = LamTron(v.PhuCap * kq.CongHuongLuong / kq.CongChuan);
        kq.TienLamThem = LamTron(luongNgay / 8 * gioQuyDoi);

        // Không hưởng lương từ 14 ngày làm việc thì không đóng bảo hiểm tháng đó
        if (kq.CongChuan - kq.CongHuongLuong < 14)
            kq.BaoHiem = LamTron(
                Math.Min(v.LuongCoBan, ts.TranLuongBaoHiem) * ts.TyLeBaoHiem);

        // Khấu trừ mỗi tháng không vượt quá tỷ lệ cho phép của phần lương sau bảo hiểm
        var sauBaoHiem = kq.TongThuNhap - kq.BaoHiem;
        kq.KhauTru = Math.Min(v.KhauTru,
            LamTron(Math.Max(0, sauBaoHiem) * ts.TyLeKhauTruToiDa));
        kq.KhauTruConLai = v.KhauTru - kq.KhauTru;
        kq.ThucLinh = sauBaoHiem - kq.KhauTru;
        return kq;
    }

    private static decimal LamTron(decimal tien) => Math.Round(tien, 0, MidpointRounding.AwayFromZero);
}
