using System.Data.Common;
using QuanLyNhanSu.Models;

namespace QuanLyNhanSu.DAL;

public class LuongDAL(KetNoi db)
{
    // ----- Thưởng, khấu trừ -----
    public Task<List<ThuongKhauTru>> ThuongKhauTruAsync(DateTime tu, DateTime den) => db.DocAsync("""
        SELECT tk.*, nv.MaNV, nv.HoTen FROM ThuongKhauTru tk JOIN NhanVien nv ON nv.Id = tk.NhanVienId
        WHERE tk.Ngay BETWEEN @tu AND @den ORDER BY tk.Ngay DESC, tk.Id DESC
        """, ChuyenTk, ("tu", tu), ("den", den));

    public async Task<ThuongKhauTru?> LayThuongKhauTruAsync(int id) => (await db.DocAsync("""
        SELECT tk.*, nv.MaNV, nv.HoTen FROM ThuongKhauTru tk JOIN NhanVien nv ON nv.Id = tk.NhanVienId WHERE tk.Id = @id
        """, ChuyenTk, ("id", id))).FirstOrDefault();

    private static ThuongKhauTru ChuyenTk(DbDataReader r) => new()
    {
        Id = r.So("Id"), NhanVienId = r.So("NhanVienId"), Loai = r.Chuoi("Loai"), Ngay = r.Ngay("Ngay"),
        SoTien = r.ThapPhan("SoTien"), LyDo = r.Chuoi("LyDo"), MaNV = r.Chuoi("MaNV"), HoTen = r.Chuoi("HoTen")
    };

    public Task ThemThuongKhauTruAsync(ThuongKhauTru t) => db.ThucThiAsync("""
        INSERT INTO ThuongKhauTru (NhanVienId, Loai, Ngay, SoTien, LyDo) VALUES (@nv, @loai, @ngay, @tien, @lydo)
        """, ("nv", t.NhanVienId), ("loai", t.Loai), ("ngay", t.Ngay), ("tien", t.SoTien), ("lydo", t.LyDo.Trim()));

    public Task XoaThuongKhauTruAsync(int id) => db.ThucThiAsync("DELETE FROM ThuongKhauTru WHERE Id = @id", ("id", id));

    // ----- Kỳ lương -----
    private const string CauKy = """
        SELECT kl.Id, kl.Thang, kl.Nam, kl.DaChot, kl.NgayTinh,
               COUNT(bl.NhanVienId) AS SoNhanVien, COALESCE(SUM(bl.ThucLinh), 0) AS TongThucLinh
        FROM KyLuong kl LEFT JOIN BangLuong bl ON bl.KyLuongId = kl.Id
        """;
    private const string NhomKy = " GROUP BY kl.Id, kl.Thang, kl.Nam, kl.DaChot, kl.NgayTinh ";

    private static KyLuong ChuyenKy(DbDataReader r) => new()
    {
        Id = r.So("Id"), Thang = r.So("Thang"), Nam = r.So("Nam"), DaChot = r.DungSai("DaChot"),
        NgayTinh = r.Ngay("NgayTinh"), SoNhanVien = r.So("SoNhanVien"), TongThucLinh = r.ThapPhan("TongThucLinh")
    };

    public Task<List<KyLuong>> KyLuongAsync() =>
        db.DocAsync(CauKy + NhomKy + "ORDER BY kl.Nam DESC, kl.Thang DESC", ChuyenKy);

    public async Task<KyLuong?> LayKyAsync(int thang, int nam) => (await db.DocAsync(
        CauKy + " WHERE kl.Thang = @t AND kl.Nam = @n" + NhomKy, ChuyenKy, ("t", thang), ("n", nam))).FirstOrDefault();

    public Task<int> TaoKyAsync(int thang, int nam, DateTime luc) => db.SoAsync("""
        INSERT INTO KyLuong (Thang, Nam, DaChot, NgayTinh) VALUES (@t, @n, 0, @luc);
        SELECT CAST(SCOPE_IDENTITY() AS INT);
        """, ("t", thang), ("n", nam), ("luc", luc));

    /// <summary>Giữ khóa kỳ lương trong giao dịch; trả về 0 nếu kỳ đã chốt.</summary>
    public Task<int> KhoaKyDangMoAsync(int kyId, DateTime luc) => db.ThucThiAsync(
        "UPDATE KyLuong SET NgayTinh = @luc WHERE Id = @id AND DaChot = 0", ("luc", luc), ("id", kyId));

    public Task ChotAsync(int kyId) => db.ThucThiAsync("UPDATE KyLuong SET DaChot = 1 WHERE Id = @id", ("id", kyId));

    // ----- Bảng lương -----
    public Task XoaBangLuongAsync(int kyId) => db.ThucThiAsync("DELETE FROM BangLuong WHERE KyLuongId = @ky", ("ky", kyId));

    public Task ThemDongAsync(int kyId, NhanVien nv, KetQuaLuong k) => db.ThucThiAsync("""
        INSERT INTO BangLuong (KyLuongId, NhanVienId, LuongCoBan, CongChuan, CongLam, CongPhep, CongLe, GioLamThem,
            LuongCong, PhuCap, TienLamThem, Thuong, BaoHiem, KhauTru, KhauTruConLai, ThucLinh)
        VALUES (@ky, @nv, @lcb, @chuan, @lam, @phep, @le, @gio, @lc, @pc, @lt, @thuong, @bh, @kt, @con, @tl)
        """, ("ky", kyId), ("nv", nv.Id), ("lcb", nv.LuongCoBan), ("chuan", k.CongChuan), ("lam", k.CongLam),
        ("phep", k.CongPhep), ("le", k.CongLe), ("gio", k.GioLamThem), ("lc", k.LuongCong), ("pc", k.PhuCap),
        ("lt", k.TienLamThem), ("thuong", k.Thuong), ("bh", k.BaoHiem), ("kt", k.KhauTru), ("con", k.KhauTruConLai),
        ("tl", k.ThucLinh));

    public Task<List<DongLuong>> BangLuongAsync(int kyId, int nhanVienId = 0) => db.DocAsync("""
        SELECT bl.*, nv.MaNV, nv.HoTen, pb.Ten AS TenPhongBan, cv.Ten AS TenChucVu
        FROM BangLuong bl
        JOIN NhanVien nv ON nv.Id = bl.NhanVienId
        JOIN PhongBan pb ON pb.Id = nv.PhongBanId
        JOIN ChucVu cv ON cv.Id = nv.ChucVuId
        WHERE bl.KyLuongId = @ky AND (@nv = 0 OR bl.NhanVienId = @nv) ORDER BY nv.MaNV
        """, r => new DongLuong
        {
            NhanVienId = r.So("NhanVienId"), MaNV = r.Chuoi("MaNV"), HoTen = r.Chuoi("HoTen"),
            TenPhongBan = r.Chuoi("TenPhongBan"), TenChucVu = r.Chuoi("TenChucVu"), LuongCoBan = r.ThapPhan("LuongCoBan"),
            KetQua = new KetQuaLuong
            {
                CongChuan = r.So("CongChuan"), CongLam = r.ThapPhan("CongLam"), CongPhep = r.ThapPhan("CongPhep"),
                CongLe = r.ThapPhan("CongLe"), GioLamThem = r.ThapPhan("GioLamThem"), LuongCong = r.ThapPhan("LuongCong"),
                PhuCap = r.ThapPhan("PhuCap"), TienLamThem = r.ThapPhan("TienLamThem"), Thuong = r.ThapPhan("Thuong"),
                BaoHiem = r.ThapPhan("BaoHiem"), KhauTru = r.ThapPhan("KhauTru"),
                KhauTruConLai = r.ThapPhan("KhauTruConLai"), ThucLinh = r.ThapPhan("ThucLinh")
            }
        }, ("ky", kyId), ("nv", nhanVienId));
}
