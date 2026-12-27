using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyNhanSu.BLL;
using QuanLyNhanSu.DAL;
using QuanLyNhanSu.Models;

namespace QuanLyNhanSu.Controllers;

public record TongQuan(int SoNhanVien, int CoMat, int DonCho, List<(string Ten, int So)> TheoPhong, List<KyLuong> KyLuong);
public record CaNhan(NhanVien NhanVien, ChamCong? HomNay, int DuocNghi, int DaNghi, List<NghiPhep> Don);

public class TrangChuController(NhanVienDAL nhanVien, ChamCongDAL chamCong, NghiPhepDAL nghiPhep, LuongDAL luong,
    ChamCongBLL chamCongBLL, NghiPhepBLL nghiPhepBLL, TimeProvider dongHo) : CoSoController
{
    public async Task<IActionResult> Index()
    {
        var nay = dongHo.GetLocalNow().Date;
        if (User.IsInRole(VaiTroHeThong.NhanVien))
        {
            var nv = await nhanVien.LayAsync(NhanVienId ?? 0);
            if (nv == null) return Forbid();
            var (duoc, da) = await nghiPhepBLL.PhepNamAsync(nv, nay.Year);
            return View("CaNhan", new CaNhan(nv, await chamCongBLL.HomNayAsync(nv.Id), duoc, da,
                await nghiPhep.CuaNhanVienAsync(nv.Id)));
        }
        var ds = await nhanVien.TimAsync("", 0, false, nay);
        return View(new TongQuan(ds.Count, (await chamCong.LayAsync(nay, nay)).Count,
            (await nghiPhep.TatCaAsync(NghiPhep.ChoDuyet)).Count,
            ds.GroupBy(n => n.TenPhongBan).Select(g => (g.Key, g.Count())).OrderByDescending(g => g.Item2).ToList(),
            (await luong.KyLuongAsync()).Take(12).Reverse().ToList()));
    }

    [AllowAnonymous]
    public IActionResult Loi() => View();
}
