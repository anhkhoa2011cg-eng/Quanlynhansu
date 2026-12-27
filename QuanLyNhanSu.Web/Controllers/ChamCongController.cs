using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyNhanSu.BLL;
using QuanLyNhanSu.DAL;
using QuanLyNhanSu.Models;

namespace QuanLyNhanSu.Controllers;

public record BangCong(int Thang, int Nam, List<NhanVien> NhanVien, Dictionary<(int, DateTime), ChamCong> Cong,
    HashSet<(int, DateTime)> Phep, HashSet<DateTime> Le);

public class ChamCongController(ChamCongDAL dal, ChamCongBLL bll, NhanVienDAL nhanVien, NghiPhepDAL nghiPhep,
    DanhMucDAL danhMuc, TimeProvider dongHo) : CoSoController
{
    [HttpPost]
    public async Task<IActionResult> Bam()
    {
        if (NhanVienId is not { } id) return Forbid();
        try { ThongBao(await bll.BamAsync(id)); }
        catch (LoiNghiepVu e) { ThongBao(e.Message, loi: true); }
        return RedirectToAction("Index", "TrangChu");
    }

    /// <summary>Bảng công tháng: quản lý xem tất cả, nhân viên chỉ xem của mình.</summary>
    public async Task<IActionResult> Index(int thang, int nam)
    {
        var nay = dongHo.GetLocalNow();
        if (thang is < 1 or > 12 || nam is < 2000 or > 2100) (thang, nam) = (nay.Month, nay.Year);
        var tu = new DateTime(nam, thang, 1);
        var den = tu.AddMonths(1).AddDays(-1);
        var chiMinh = User.IsInRole(VaiTroHeThong.NhanVien) ? NhanVienId ?? -1 : 0;

        var ds = await nhanVien.TrongKhoangAsync(tu, den);
        if (chiMinh != 0) ds = ds.Where(n => n.Id == chiMinh).ToList();
        var phep = (await nghiPhep.TrongKhoangAsync(tu, den, NghiPhep.DaDuyet))
            .SelectMany(n => NghiPhepBLL.CacNgay(n.TuNgay, n.DenNgay).Select(d => (n.NhanVienId, d))).ToHashSet();
        return View(new BangCong(thang, nam, ds,
            (await dal.LayAsync(tu, den, chiMinh)).ToDictionary(c => (c.NhanVienId, c.Ngay)), phep,
            (await danhMuc.NgayLeAsync(tu, den)).Select(n => n.Ngay).ToHashSet()));
    }

    [HttpPost, Authorize(Roles = VaiTroHeThong.QuanLy)]
    public async Task<IActionResult> Sua(int nhanVienId, DateTime ngay, TimeSpan? vao, TimeSpan? ra)
    {
        if (ModelState.IsValid) await ThuAsync(() => bll.SuaAsync(nhanVienId, ngay.Date, vao, ra), "Đã cập nhật công");
        else ThongBao(LoiNhap(), loi: true);
        return RedirectToAction(nameof(Index), new { thang = ngay.Month, nam = ngay.Year });
    }
}
