using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyNhanSu.BLL;
using QuanLyNhanSu.DAL;
using QuanLyNhanSu.Models;

namespace QuanLyNhanSu.Controllers;

public class LuongController(LuongDAL dal, LuongBLL bll, TimeProvider dongHo) : CoSoController
{
    [Authorize(Roles = VaiTroHeThong.QuanLy)]
    public async Task<IActionResult> Index()
    {
        ViewBag.Nay = dongHo.GetLocalNow().Date;
        return View(await dal.KyLuongAsync());
    }

    [HttpPost, Authorize(Roles = VaiTroHeThong.QuanLy)]
    public async Task<IActionResult> Tinh(int thang, int nam)
    {
        var xong = await ThuAsync(() => bll.TinhAsync(thang, nam), $"Đã tính lương tháng {thang}/{nam}");
        return xong ? RedirectToAction(nameof(Bang), new { thang, nam }) : RedirectToAction(nameof(Index));
    }

    [HttpPost, Authorize(Roles = VaiTroHeThong.QuanLy)]
    public async Task<IActionResult> Chot(int thang, int nam)
    {
        if (await dal.LayKyAsync(thang, nam) == null) return NotFound();
        await ThuAsync(() => bll.ChotAsync(thang, nam), $"Đã chốt lương tháng {thang}/{nam}");
        return RedirectToAction(nameof(Bang), new { thang, nam });
    }

    [Authorize(Roles = VaiTroHeThong.QuanLy)]
    public async Task<IActionResult> Bang(int thang, int nam)
    {
        var ky = await dal.LayKyAsync(thang, nam);
        if (ky == null) return NotFound();
        ViewBag.Ky = ky;
        return View(await dal.BangLuongAsync(ky.Id));
    }

    /// <summary>Nhân viên chỉ xem được phiếu của mình ở kỳ đã chốt.</summary>
    public async Task<IActionResult> Phieu(int thang, int nam, int nhanVienId)
    {
        var laNhanVien = User.IsInRole(VaiTroHeThong.NhanVien);
        if (laNhanVien) nhanVienId = NhanVienId ?? -1;
        var ky = await dal.LayKyAsync(thang, nam);
        if (ky == null || nhanVienId == 0 || (laNhanVien && !ky.DaChot))
            return NotFound();
        var dong = (await dal.BangLuongAsync(ky.Id, nhanVienId)).FirstOrDefault();
        if (dong == null) return NotFound();
        ViewBag.Ky = ky;
        return View(dong);
    }

    public async Task<IActionResult> CuaToi() =>
        View((await dal.KyLuongAsync()).Where(k => k.DaChot).ToList());

    /// <summary>Xuất bảng lương ra tệp CSV, mở được bằng Excel.</summary>
    [Authorize(Roles = VaiTroHeThong.QuanLy)]
    public async Task<IActionResult> Xuat(int thang, int nam)
    {
        var ky = await dal.LayKyAsync(thang, nam);
        if (ky == null) return NotFound();
        var sb = new StringBuilder("sep=;\r\n");
        sb.Append("Mã NV;Họ tên;Phòng ban;Lương cơ bản;Công chuẩn;Công hưởng lương;Giờ làm thêm;Lương công;Phụ cấp;")
          .Append("Tiền làm thêm;Thưởng;Bảo hiểm;Khấu trừ;Thực lĩnh\r\n");
        foreach (var d in await dal.BangLuongAsync(ky.Id))
        {
            var k = d.KetQua;
            object[] cot = [d.MaNV, d.HoTen, d.TenPhongBan, d.LuongCoBan, k.CongChuan, DinhDang.So(k.CongHuongLuong),
                DinhDang.So(k.GioLamThem), k.LuongCong, k.PhuCap, k.TienLamThem, k.Thuong, k.BaoHiem, k.KhauTru, k.ThucLinh];
            sb.AppendJoin(';', cot.Select(OCsv)).Append("\r\n");
        }
        var bom = Encoding.UTF8.GetPreamble();                    // giúp Excel nhận đúng tiếng Việt
        return File([.. bom, .. Encoding.UTF8.GetBytes(sb.ToString())], "text/csv", $"bang_luong_{nam}_{thang:00}.csv");
    }

    /// <summary>Bọc dấu nháy và vô hiệu hóa nội dung có thể bị Excel hiểu là công thức.</summary>
    private static string OCsv(object o)
    {
        var s = o is decimal d ? d.ToString("0") : o.ToString() ?? "";
        if (o is string && s.Length > 0 && "=+-@".Contains(s[0])) s = "'" + s;
        return s.IndexOfAny([';', '"', '\n', '\r']) >= 0 ? $"\"{s.Replace("\"", "\"\"")}\"" : s;
    }
}
