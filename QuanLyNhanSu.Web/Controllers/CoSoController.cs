using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using QuanLyNhanSu.BLL;

namespace QuanLyNhanSu.Controllers;

/// <summary>Phần dùng chung: thông tin người đăng nhập và cách xử lý lỗi nghiệp vụ.</summary>
public abstract class CoSoController : Controller
{
    protected int TaiKhoanId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>Mã nhân viên của người đăng nhập, lấy từ phiên chứ không lấy từ địa chỉ trang.</summary>
    protected int? NhanVienId => int.TryParse(User.FindFirstValue("NhanVienId"), out var id) ? id : null;

    protected void ThongBao(string noiDung, bool loi = false) => TempData[loi ? "Loi" : "ThanhCong"] = noiDung;

    /// <summary>Thực hiện thao tác; lỗi nghiệp vụ được chuyển thành thông báo.</summary>
    protected async Task<bool> ThuAsync(Func<Task> viec, string thanhCong)
    {
        try
        {
            await viec();
            ThongBao(thanhCong);
            return true;
        }
        catch (LoiNghiepVu e)
        {
            ThongBao(e.Message, loi: true);
            return false;
        }
    }

    protected string LoiNhap() => string.Join(". ",
        ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
}
