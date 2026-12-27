using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyNhanSu.BLL;
using QuanLyNhanSu.DAL;
using QuanLyNhanSu.Models;

namespace QuanLyNhanSu.Controllers;

[Authorize(Roles = VaiTroHeThong.QuanLy)]
public class ThuongKhauTruController(LuongDAL dal, LuongBLL luong, NhanVienDAL nhanVien, TimeProvider dongHo) : CoSoController
{
    public async Task<IActionResult> Index(int thang, int nam)
    {
        var nay = dongHo.GetLocalNow();
        if (thang is < 1 or > 12 || nam is < 2000 or > 2100) (thang, nam) = (nay.Month, nay.Year);
        var tu = new DateTime(nam, thang, 1);
        var den = tu.AddMonths(1).AddDays(-1);
        ViewBag.Thang = thang;
        ViewBag.Nam = nam;
        ViewBag.NhanVien = await nhanVien.TrongKhoangAsync(tu, den);
        return View(await dal.ThuongKhauTruAsync(tu, den));
    }

    [HttpPost]
    public async Task<IActionResult> Them(ThuongKhauTru t)
    {
        if (!ModelState.IsValid) ThongBao(LoiNhap(), loi: true);
        else await ThuAsync(async () =>
        {
            await luong.YeuCauKyMoAsync(t.Ngay, t.Ngay);
            await dal.ThemThuongKhauTruAsync(t);
        }, "Đã lưu");
        return RedirectToAction(nameof(Index), new { thang = t.Ngay.Month, nam = t.Ngay.Year });
    }

    [HttpPost]
    public async Task<IActionResult> Xoa(int id)
    {
        var t = await dal.LayThuongKhauTruAsync(id);
        if (t == null) return NotFound();
        await ThuAsync(async () =>
        {
            await luong.YeuCauKyMoAsync(t.Ngay, t.Ngay);
            await dal.XoaThuongKhauTruAsync(id);
        }, "Đã xóa");
        return RedirectToAction(nameof(Index), new { thang = t.Ngay.Month, nam = t.Ngay.Year });
    }
}
