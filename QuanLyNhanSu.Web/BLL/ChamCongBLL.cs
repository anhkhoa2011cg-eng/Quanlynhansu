using QuanLyNhanSu.DAL;
using QuanLyNhanSu.Models;

namespace QuanLyNhanSu.BLL;

public class ChamCongBLL(ChamCongDAL dal, NhanVienDAL nhanVien, LuongBLL luong, TimeProvider dongHo)
{
    private DateTime BayGio()
    {
        var n = dongHo.GetLocalNow().DateTime;
        return n.AddTicks(-(n.Ticks % TimeSpan.TicksPerSecond));
    }

    public async Task<ChamCong?> HomNayAsync(int nhanVienId) =>
        (await dal.LayAsync(BayGio().Date, BayGio().Date, nhanVienId)).FirstOrDefault();

    /// <summary>Lần bấm đầu tiên trong ngày là giờ vào, các lần sau cập nhật giờ ra.</summary>
    public async Task<string> BamAsync(int nhanVienId)
    {
        var luc = BayGio();
        await KiemTraAsync(nhanVienId, luc.Date);
        var c = await HomNayAsync(nhanVienId);
        if (c == null)
        {
            await dal.LuuAsync(new ChamCong { NhanVienId = nhanVienId, Ngay = luc.Date, GioVao = luc });
            return $"Đã ghi giờ vào {luc:HH:mm}";
        }
        if (luc <= c.GioVao.AddMinutes(1)) throw new LoiNghiepVu("Bạn vừa chấm giờ vào");
        c.GioRa = luc;
        await dal.LuuAsync(c);
        return $"Đã ghi giờ ra {luc:HH:mm}";
    }

    /// <summary>Nhân sự sửa công. Để trống giờ vào nghĩa là xóa bản ghi.</summary>
    public async Task SuaAsync(int nhanVienId, DateTime ngay, TimeSpan? vao, TimeSpan? ra)
    {
        await KiemTraAsync(nhanVienId, ngay);
        if (ngay > BayGio().Date) throw new LoiNghiepVu("Không chấm công cho ngày chưa đến");
        if (vao == null)
        {
            if (ra != null) throw new LoiNghiepVu("Hãy nhập giờ vào");
            await dal.XoaAsync(nhanVienId, ngay);
            return;
        }
        if (ra <= vao) throw new LoiNghiepVu("Giờ ra phải sau giờ vào");
        await dal.LuuAsync(new ChamCong { NhanVienId = nhanVienId, Ngay = ngay, GioVao = ngay + vao.Value, GioRa = ngay + ra });
    }

    private async Task KiemTraAsync(int nhanVienId, DateTime ngay)
    {
        var nv = await nhanVien.LayAsync(nhanVienId) ?? throw new LoiNghiepVu("Không tìm thấy nhân viên");
        if (ngay < nv.NgayVaoLam || ngay > nv.NgayNghiViec)
            throw new LoiNghiepVu("Ngày này nằm ngoài thời gian làm việc của nhân viên");
        await luong.YeuCauKyMoAsync(ngay, ngay);
    }
}
