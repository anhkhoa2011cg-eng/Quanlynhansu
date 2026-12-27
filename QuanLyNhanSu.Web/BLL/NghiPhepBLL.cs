using QuanLyNhanSu.DAL;
using QuanLyNhanSu.Models;

namespace QuanLyNhanSu.BLL;

public class NghiPhepBLL(KetNoi db, NghiPhepDAL dal, NhanVienDAL nhanVien, DanhMucDAL danhMuc,
    LuongBLL luong, TimeProvider dongHo)
{
    public static IEnumerable<DateTime> CacNgay(DateTime tu, DateTime den)
    {
        for (var d = tu.Date; d <= den.Date; d = d.AddDays(1)) yield return d;
    }

    /// <summary>
    /// Số ngày phép năm: 12 ngày, thêm 1 ngày cho mỗi 5 năm làm việc. Năm đầu tính theo số tháng làm việc.
    /// </summary>
    public static int SoNgayPhepNam(DateTime vaoLam, int nam)
    {
        if (vaoLam.Year > nam) return 0;
        if (vaoLam.Year == nam) return 12 - vaoLam.Month + (vaoLam.Day <= 15 ? 1 : 0);
        return 12 + (nam - vaoLam.Year) / 5;
    }

    public async Task<(int DuocNghi, int DaDung)> PhepNamAsync(NhanVien nv, int nam)
    {
        var don = await dal.CuaNhanVienAsync(nv.Id);
        var daDung = don.Where(n => n.Loai == NghiPhep.PhepNam && n.TuNgay.Year == nam
            && n.TrangThai != NghiPhep.TuChoi).Sum(n => n.SoNgay);
        return (SoNgayPhepNam(nv.NgayVaoLam, nam), daDung);
    }

    public Task GuiDonAsync(int nhanVienId, NghiPhep don) => db.GiaoDichAsync(async () =>
    {
        var nv = await nhanVien.LayAsync(nhanVienId) ?? throw new LoiNghiepVu("Không tìm thấy nhân viên");
        if (don.DenNgay < don.TuNgay) throw new LoiNghiepVu("Ngày kết thúc phải từ ngày bắt đầu trở đi");
        if (don.TuNgay.Year != don.DenNgay.Year)
            throw new LoiNghiepVu("Đơn kéo dài qua hai năm, hãy tách thành hai đơn");
        if (don.TuNgay < nv.NgayVaoLam || don.DenNgay > nv.NgayNghiViec)
            throw new LoiNghiepVu("Ngày nghỉ nằm ngoài thời gian làm việc");
        await luong.YeuCauKyMoAsync(don.TuNgay, don.DenNgay);

        var trung = (await dal.CuaNhanVienAsync(nhanVienId)).Any(n =>
            n.TrangThai != NghiPhep.TuChoi
            && n.TuNgay <= don.DenNgay && n.DenNgay >= don.TuNgay);
        if (trung) throw new LoiNghiepVu("Đã có đơn nghỉ trùng khoảng thời gian này");

        // Chỉ đếm ngày làm việc: bỏ thứ Bảy, Chủ nhật và ngày lễ
        var le = (await danhMuc.NgayLeAsync(don.TuNgay, don.DenNgay))
            .Select(n => n.Ngay).ToHashSet();
        don.SoNgay = CacNgay(don.TuNgay, don.DenNgay)
            .Count(d => !BoTinhLuong.CuoiTuan(d) && !le.Contains(d));
        if (don.SoNgay == 0)
            throw new LoiNghiepVu("Khoảng thời gian không có ngày làm việc nào");

        if (don.Loai == NghiPhep.PhepNam)
        {
            var (duoc, daDung) = await PhepNamAsync(nv, don.TuNgay.Year);
            if (daDung + don.SoNgay > duoc)
                throw new LoiNghiepVu(
                    $"Chỉ còn {duoc - daDung} ngày phép, đơn cần {don.SoNgay} ngày");
        }
        don.NhanVienId = nhanVienId;
        don.NgayTao = dongHo.GetLocalNow().DateTime;
        await dal.ThemAsync(don);
    });

    public Task DuyetAsync(int id, bool dongY, int nguoiDuyetId, int? nhanVienCuaNguoiDuyet) => db.GiaoDichAsync(async () =>
    {
        var don = await dal.LayAsync(id) ?? throw new LoiNghiepVu("Không tìm thấy đơn");
        if (don.NhanVienId == nhanVienCuaNguoiDuyet)
            throw new LoiNghiepVu("Không thể tự duyệt đơn của chính mình");
        await luong.YeuCauKyMoAsync(don.TuNgay, don.DenNgay);
        if (await dal.DuyetAsync(id, dongY ? NghiPhep.DaDuyet : NghiPhep.TuChoi, nguoiDuyetId) == 0)
            throw new LoiNghiepVu("Đơn này đã được xử lý");
    });
}
