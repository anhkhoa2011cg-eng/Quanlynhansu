using Microsoft.Extensions.Options;
using QuanLyNhanSu.DAL;
using QuanLyNhanSu.Models;

namespace QuanLyNhanSu.BLL;

public class LuongBLL(KetNoi db, LuongDAL luong, NhanVienDAL nhanVien, ChamCongDAL chamCong,
    NghiPhepDAL nghiPhep, DanhMucDAL danhMuc, IOptions<ThamSoLuong> thamSo, TimeProvider dongHo)
{
    /// <summary>Tính lại bảng lương của tháng. Có thể chạy nhiều lần cho đến khi chốt.</summary>
    public Task TinhAsync(int thang, int nam) => db.GiaoDichAsync(async () =>
    {
        var luc = dongHo.GetLocalNow().DateTime;
        if (thang is < 1 or > 12 || nam is < 2000 or > 2100)
            throw new LoiNghiepVu("Tháng tính lương không hợp lệ");
        var tu = new DateTime(nam, thang, 1);
        var den = tu.AddMonths(1).AddDays(-1);
        if (tu > luc) throw new LoiNghiepVu("Không tính lương cho tháng chưa đến");

        var kyId = (await luong.LayKyAsync(thang, nam))?.Id
            ?? await luong.TaoKyAsync(thang, nam, luc);
        if (await luong.KhoaKyDangMoAsync(kyId, luc) == 0)
            throw new LoiNghiepVu($"Kỳ lương {thang}/{nam} đã chốt, không thể tính lại");

        // Đọc dữ liệu cả tháng một lần rồi nhóm theo nhân viên
        var cong = (await chamCong.LayAsync(tu, den)).ToLookup(c => c.NhanVienId);
        var phep = (await nghiPhep.TrongKhoangAsync(tu, den, NghiPhep.DaDuyet))
            .Where(n => n.Loai == NghiPhep.PhepNam).ToLookup(n => n.NhanVienId);
        var khoan = (await luong.ThuongKhauTruAsync(tu, den))
            .ToLookup(t => (t.NhanVienId, t.Loai));
        var le = (await danhMuc.NgayLeAsync(tu, den)).Select(n => n.Ngay).ToHashSet();

        await luong.XoaBangLuongAsync(kyId);
        foreach (var nv in await nhanVien.TrongKhoangAsync(tu, den))
        {
            var kq = BoTinhLuong.Tinh(new DauVaoLuong
            {
                Thang = thang, Nam = nam, LuongCoBan = nv.LuongCoBan, PhuCap = nv.PhuCap,
                NgayVaoLam = nv.NgayVaoLam, NgayNghiViec = nv.NgayNghiViec, NgayLe = le,
                ChamCong = cong[nv.Id].ToDictionary(c => c.Ngay),
                NgayPhep = phep[nv.Id]
                    .SelectMany(n => NghiPhepBLL.CacNgay(n.TuNgay, n.DenNgay)).ToHashSet(),
                Thuong = khoan[(nv.Id, "Thuong")].Sum(t => t.SoTien),
                KhauTru = khoan[(nv.Id, "KhauTru")].Sum(t => t.SoTien)
            }, thamSo.Value);
            await luong.ThemDongAsync(kyId, nv, kq);
        }
    });

    /// <summary>Tính lại lần cuối rồi khóa kỳ lương và dữ liệu của tháng.</summary>
    public Task ChotAsync(int thang, int nam) => db.GiaoDichAsync(async () =>
    {
        var tu = new DateTime(nam, thang, 1);
        var den = tu.AddMonths(1).AddDays(-1);
        if (dongHo.GetLocalNow().Date <= den)
            throw new LoiNghiepVu("Chỉ chốt lương khi tháng đã kết thúc");
        var cho = await nghiPhep.TrongKhoangAsync(tu, den, NghiPhep.ChoDuyet);
        if (cho.Count > 0)
            throw new LoiNghiepVu($"Còn {cho.Count} đơn nghỉ phép chưa duyệt");
        await TinhAsync(thang, nam);
        await luong.ChotAsync((await luong.LayKyAsync(thang, nam))!.Id);
    });

    /// <summary>Chặn thay đổi dữ liệu thuộc tháng đã chốt lương.</summary>
    public async Task YeuCauKyMoAsync(DateTime tu, DateTime den)
    {
        for (var t = new DateTime(tu.Year, tu.Month, 1); t <= den; t = t.AddMonths(1))
            if ((await luong.LayKyAsync(t.Month, t.Year))?.DaChot == true)
                throw new LoiNghiepVu($"Kỳ lương {t.Month}/{t.Year} đã chốt, không thể thay đổi dữ liệu");
    }
}
