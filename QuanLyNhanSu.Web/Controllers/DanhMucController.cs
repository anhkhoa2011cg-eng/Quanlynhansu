using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyNhanSu.BLL;
using QuanLyNhanSu.DAL;
using QuanLyNhanSu.Models;

namespace QuanLyNhanSu.Controllers;

public record DanhMuc(List<PhongBan> PhongBan, List<ChucVu> ChucVu, List<NgayLe> NgayLe);

[Authorize(Roles = VaiTroHeThong.QuanLy)]
public class DanhMucController(DanhMucDAL dal, LuongBLL luong, TimeProvider dongHo) : CoSoController
{
    public async Task<IActionResult> Index()
    {
        var nam = dongHo.GetLocalNow().Year;
        return View(new DanhMuc(await dal.PhongBanAsync(), await dal.ChucVuAsync(),
            await dal.NgayLeAsync(new(nam, 1, 1), new(nam + 1, 12, 31))));
    }

    [HttpPost]
    public Task<IActionResult> LuuPhongBan(PhongBan p) => LamAsync(async () =>
    {
        if (await dal.TrungPhongBanAsync(p)) throw new LoiNghiepVu("Mã phòng ban đã tồn tại");
        await dal.LuuPhongBanAsync(p);
    }, "Đã lưu phòng ban");

    [HttpPost]
    public Task<IActionResult> LuuChucVu(ChucVu c) => LamAsync(async () =>
    {
        if (await dal.TrungChucVuAsync(c)) throw new LoiNghiepVu("Tên chức vụ đã tồn tại");
        await dal.LuuChucVuAsync(c);
    }, "Đã lưu chức vụ");

    [HttpPost]
    public Task<IActionResult> XoaPhongBan(int id) => LamAsync(async () =>
    {
        if (await dal.XoaPhongBanAsync(id) == 0) throw new LoiNghiepVu("Phòng ban đang có nhân viên, không thể xóa");
    }, "Đã xóa phòng ban");

    [HttpPost]
    public Task<IActionResult> XoaChucVu(int id) => LamAsync(async () =>
    {
        if (await dal.XoaChucVuAsync(id) == 0) throw new LoiNghiepVu("Chức vụ đang được sử dụng, không thể xóa");
    }, "Đã xóa chức vụ");

    [HttpPost]
    public Task<IActionResult> LuuNgayLe(DateTime ngay, string? ten) => LamAsync(async () =>
    {
        if (string.IsNullOrWhiteSpace(ten) || ngay.Year < 2000) throw new LoiNghiepVu("Nhập ngày và tên ngày lễ");
        await luong.YeuCauKyMoAsync(ngay, ngay);
        await dal.ThemNgayLeAsync(new(ngay.Date, ten.Trim()));
    }, "Đã lưu ngày lễ");

    [HttpPost]
    public Task<IActionResult> XoaNgayLe(DateTime ngay) => LamAsync(async () =>
    {
        await luong.YeuCauKyMoAsync(ngay, ngay);
        await dal.XoaNgayLeAsync(ngay.Date);
    }, "Đã xóa ngày lễ");

    private async Task<IActionResult> LamAsync(Func<Task> viec, string xong)
    {
        if (ModelState.IsValid) await ThuAsync(viec, xong);
        else ThongBao(LoiNhap(), loi: true);
        return RedirectToAction(nameof(Index));
    }
}
