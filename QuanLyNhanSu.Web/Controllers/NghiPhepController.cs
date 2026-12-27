using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyNhanSu.BLL;
using QuanLyNhanSu.DAL;
using QuanLyNhanSu.Models;

namespace QuanLyNhanSu.Controllers;

public class NghiPhepController(NghiPhepDAL dal, NghiPhepBLL bll) : CoSoController
{
    [Authorize(Roles = VaiTroHeThong.QuanLy)]
    public async Task<IActionResult> Index(string? trangThai)
    {
        ViewBag.TrangThai = trangThai ?? "";
        return View(await dal.TatCaAsync(trangThai ?? ""));
    }

    [HttpPost, Authorize(Roles = VaiTroHeThong.QuanLy)]
    public async Task<IActionResult> Duyet(int id, bool dongY)
    {
        await ThuAsync(() => bll.DuyetAsync(id, dongY, TaiKhoanId, NhanVienId), dongY ? "Đã duyệt đơn" : "Đã từ chối đơn");
        return RedirectToAction(nameof(Index), new { trangThai = NghiPhep.ChoDuyet });
    }

    [HttpPost]
    public async Task<IActionResult> Gui([Bind("Loai,TuNgay,DenNgay,LyDo")] NghiPhep don)
    {
        if (NhanVienId is not { } id) return Forbid();
        if (ModelState.IsValid) await ThuAsync(() => bll.GuiDonAsync(id, don), "Đã gửi đơn nghỉ phép");
        else ThongBao(LoiNhap(), loi: true);
        return RedirectToAction("Index", "TrangChu");
    }

    [HttpPost]
    public async Task<IActionResult> Huy(int id)
    {
        await ThuAsync(async () =>
        {
            if (await dal.HuyAsync(id, NhanVienId ?? 0) == 0) throw new LoiNghiepVu("Không thể hủy đơn này");
        }, "Đã hủy đơn");
        return RedirectToAction("Index", "TrangChu");
    }
}
