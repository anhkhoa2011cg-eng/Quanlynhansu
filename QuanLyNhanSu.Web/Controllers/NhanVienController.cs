using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyNhanSu.DAL;
using QuanLyNhanSu.Models;

namespace QuanLyNhanSu.Controllers;

[Authorize(Roles = VaiTroHeThong.QuanLy)]
public class NhanVienController(NhanVienDAL dal, DanhMucDAL danhMuc, TimeProvider dongHo) : CoSoController
{
    public async Task<IActionResult> Index(string? q, int phongBanId, bool caNghiViec)
    {
        ViewBag.PhongBan = await danhMuc.PhongBanAsync();
        ViewBag.Q = q;
        ViewBag.PhongBanId = phongBanId;
        ViewBag.CaNghiViec = caNghiViec;
        return View(await dal.TimAsync(q, phongBanId, caNghiViec, dongHo.GetLocalNow().Date));
    }

    public async Task<IActionResult> Sua(int id)
    {
        var nv = id == 0 ? new NhanVien() : await dal.LayAsync(id);
        return nv == null ? NotFound() : await BieuMauAsync(nv);
    }

    [HttpPost]
    public async Task<IActionResult> Sua(NhanVien nv)
    {
        if (ModelState.IsValid && await dal.TrungMaAsync(nv.MaNV, nv.Id))
            ModelState.AddModelError(nameof(nv.MaNV), "Mã nhân viên đã tồn tại");
        if (!ModelState.IsValid) return await BieuMauAsync(nv);
        await dal.LuuAsync(nv);
        ThongBao($"Đã lưu hồ sơ {nv.HoTen}");
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> BieuMauAsync(NhanVien nv)
    {
        ViewBag.PhongBan = await danhMuc.PhongBanAsync();
        ViewBag.ChucVu = await danhMuc.ChucVuAsync();
        return View("Sua", nv);
    }
}
