using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using QuanLyNhanSu.BLL;
using QuanLyNhanSu.DAL;
using QuanLyNhanSu.Models;

namespace QuanLyNhanSu.Controllers;

public class TaiKhoanController(TaiKhoanDAL dal, NhanVienDAL nhanVien, TimeProvider dongHo) : CoSoController
{
    [AllowAnonymous, HttpGet]
    public IActionResult DangNhap() => View();

    [AllowAnonymous, HttpPost, EnableRateLimiting("dang-nhap")]
    public async Task<IActionResult> DangNhap(string? tenDangNhap, string? matKhau, string? returnUrl)
    {
        var tk = await dal.TheoTenAsync((tenDangNhap ?? "").Trim());
        if (tk is not { HoatDong: true } || !MatKhau.KiemTra(matKhau ?? "", tk.MatKhauBam))
        {
            ViewBag.Loi = "Tên đăng nhập hoặc mật khẩu không đúng";
            ViewBag.Ten = tenDangNhap;
            return View();
        }
        var thongTin = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, tk.Id.ToString()),
            new(ClaimTypes.Name, tk.HoTen),
            new(ClaimTypes.Role, tk.VaiTro)
        };
        if (tk.NhanVienId is { } nv) thongTin.Add(new("NhanVienId", nv.ToString()));
        await HttpContext.SignInAsync(new ClaimsPrincipal(new ClaimsIdentity(thongTin, "matkhau")));
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction("Index", "TrangChu");
    }

    [HttpPost]
    public async Task<IActionResult> DangXuat()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction(nameof(DangNhap));
    }

    [AllowAnonymous]
    public IActionResult KhongCoQuyen()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    public IActionResult DoiMatKhau() => View();

    [HttpPost]
    public async Task<IActionResult> DoiMatKhau(string? cu, string? moi, string? nhapLai)
    {
        var xong = await ThuAsync(async () =>
        {
            var tk = (await dal.LayAsync(TaiKhoanId))!;
            if (!MatKhau.KiemTra(cu ?? "", tk.MatKhauBam)) throw new LoiNghiepVu("Mật khẩu hiện tại không đúng");
            KiemTraMatKhau(moi);
            if (moi != nhapLai) throw new LoiNghiepVu("Hai lần nhập mật khẩu mới không giống nhau");
            await dal.DoiMatKhauAsync(tk.Id, MatKhau.Bam(moi!));
        }, "Đã đổi mật khẩu");
        return xong ? RedirectToAction("Index", "TrangChu") : RedirectToAction(nameof(DoiMatKhau));
    }

    private static void KiemTraMatKhau(string? mk)
    {
        if (mk is not { Length: >= 8 and <= 100 }) throw new LoiNghiepVu("Mật khẩu cần từ 8 đến 100 ký tự");
    }

    // ----- Quản trị tài khoản -----

    [Authorize(Roles = VaiTroHeThong.QuanTri)]
    public async Task<IActionResult> Index()
    {
        ViewBag.NhanVien = await nhanVien.TimAsync("", 0, false, dongHo.GetLocalNow().Date);
        return View(await dal.TatCaAsync());
    }

    [HttpPost, Authorize(Roles = VaiTroHeThong.QuanTri)]
    public async Task<IActionResult> Them(string? tenDangNhap, string? matKhau, string? vaiTro, int nhanVienId)
    {
        await ThuAsync(async () =>
        {
            var ten = (tenDangNhap ?? "").Trim().ToLowerInvariant();
            if (!Regex.IsMatch(ten, "^[a-z0-9._]{3,50}$"))
                throw new LoiNghiepVu("Tên đăng nhập gồm 3-50 chữ cái không dấu, chữ số, dấu chấm hoặc gạch dưới");
            KiemTraMatKhau(matKhau);
            if (vaiTro is not (VaiTroHeThong.QuanTri or VaiTroHeThong.NhanSu or VaiTroHeThong.NhanVien))
                throw new LoiNghiepVu("Chọn vai trò");
            if (vaiTro == VaiTroHeThong.NhanVien && nhanVienId == 0)
                throw new LoiNghiepVu("Tài khoản nhân viên phải gắn với một hồ sơ nhân viên");
            if (await dal.TheoTenAsync(ten) != null) throw new LoiNghiepVu("Tên đăng nhập đã tồn tại");
            await dal.ThemAsync(new TaiKhoan
            {
                TenDangNhap = ten, MatKhauBam = MatKhau.Bam(matKhau!), VaiTro = vaiTro,
                NhanVienId = nhanVienId == 0 ? null : nhanVienId
            });
        }, "Đã tạo tài khoản");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, Authorize(Roles = VaiTroHeThong.QuanTri)]
    public async Task<IActionResult> Khoa(int id, bool hoatDong)
    {
        await ThuAsync(async () =>
        {
            if (id == TaiKhoanId) throw new LoiNghiepVu("Không thể khóa tài khoản đang dùng");
            await dal.DoiHoatDongAsync(id, hoatDong);
        }, hoatDong ? "Đã mở khóa tài khoản" : "Đã khóa tài khoản");
        return RedirectToAction(nameof(Index));
    }
}
