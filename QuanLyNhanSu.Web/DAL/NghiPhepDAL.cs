using System.Data.Common;
using QuanLyNhanSu.Models;

namespace QuanLyNhanSu.DAL;

public class NghiPhepDAL(KetNoi db)
{
    private const string CauChon =
        "SELECT np.*, nv.MaNV, nv.HoTen FROM NghiPhep np JOIN NhanVien nv ON nv.Id = np.NhanVienId ";

    private static NghiPhep Chuyen(DbDataReader r) => new()
    {
        Id = r.So("Id"), NhanVienId = r.So("NhanVienId"), Loai = r.Chuoi("Loai"),
        TuNgay = r.Ngay("TuNgay").Date, DenNgay = r.Ngay("DenNgay").Date, SoNgay = r.So("SoNgay"),
        LyDo = r.Chuoi("LyDo"), TrangThai = r.Chuoi("TrangThai"), NgayTao = r.Ngay("NgayTao"),
        MaNV = r.Chuoi("MaNV"), HoTen = r.Chuoi("HoTen")
    };

    public Task<List<NghiPhep>> TatCaAsync(string trangThai = "") => db.DocAsync(
        CauChon + "WHERE (@tt = '' OR np.TrangThai = @tt) ORDER BY np.Id DESC", Chuyen, ("tt", trangThai));

    public Task<List<NghiPhep>> CuaNhanVienAsync(int nhanVienId) => db.DocAsync(
        CauChon + "WHERE np.NhanVienId = @nv ORDER BY np.Id DESC", Chuyen, ("nv", nhanVienId));

    public Task<List<NghiPhep>> TrongKhoangAsync(DateTime tu, DateTime den, string trangThai) => db.DocAsync(
        CauChon + "WHERE np.TuNgay <= @den AND np.DenNgay >= @tu AND np.TrangThai = @tt", Chuyen,
        ("tu", tu), ("den", den), ("tt", trangThai));

    public async Task<NghiPhep?> LayAsync(int id) =>
        (await db.DocAsync(CauChon + "WHERE np.Id = @id", Chuyen, ("id", id))).FirstOrDefault();

    public Task ThemAsync(NghiPhep n) => db.ThucThiAsync("""
        INSERT INTO NghiPhep (NhanVienId, Loai, TuNgay, DenNgay, SoNgay, LyDo, TrangThai, NgayTao)
        VALUES (@nv, @loai, @tu, @den, @so, @lydo, 'ChoDuyet', @tao)
        """, ("nv", n.NhanVienId), ("loai", n.Loai), ("tu", n.TuNgay), ("den", n.DenNgay), ("so", n.SoNgay),
        ("lydo", n.LyDo.Trim()), ("tao", n.NgayTao));

    /// <summary>Chỉ đổi trạng thái đơn đang chờ, nên hai người duyệt cùng lúc không ghi đè nhau.</summary>
    public Task<int> DuyetAsync(int id, string trangThai, int nguoiDuyetId) => db.ThucThiAsync("""
        UPDATE NghiPhep SET TrangThai = @tt, NguoiDuyetId = @nguoi
        WHERE Id = @id AND TrangThai = 'ChoDuyet'
        """, ("tt", trangThai), ("nguoi", nguoiDuyetId), ("id", id));

    public Task<int> HuyAsync(int id, int nhanVienId) => db.ThucThiAsync(
        "DELETE FROM NghiPhep WHERE Id = @id AND NhanVienId = @nv AND TrangThai = 'ChoDuyet'",
        ("id", id), ("nv", nhanVienId));
}
