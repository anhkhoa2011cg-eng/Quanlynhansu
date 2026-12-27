using System.Data.Common;
using QuanLyNhanSu.Models;

namespace QuanLyNhanSu.DAL;

public class NhanVienDAL(KetNoi db)
{
    private const string CauChon = """
        SELECT nv.*, pb.Ten AS TenPhongBan, cv.Ten AS TenChucVu, cv.PhuCap
        FROM NhanVien nv
        JOIN PhongBan pb ON pb.Id = nv.PhongBanId
        JOIN ChucVu cv ON cv.Id = nv.ChucVuId
        """;

    private static NhanVien Chuyen(DbDataReader r) => new()
    {
        Id = r.So("Id"), MaNV = r.Chuoi("MaNV"), HoTen = r.Chuoi("HoTen"),
        GioiTinh = r.Chuoi("GioiTinh"), NgaySinh = r.Ngay("NgaySinh"),
        DienThoai = r.Chuoi("DienThoai"), Email = r.Chuoi("Email"), DiaChi = r.Chuoi("DiaChi"),
        PhongBanId = r.So("PhongBanId"), ChucVuId = r.So("ChucVuId"),
        NgayVaoLam = r.Ngay("NgayVaoLam"), NgayNghiViec = r.NgayRong("NgayNghiViec"),
        LuongCoBan = r.ThapPhan("LuongCoBan"), PhuCap = r.ThapPhan("PhuCap"),
        TenPhongBan = r.Chuoi("TenPhongBan"), TenChucVu = r.Chuoi("TenChucVu")
    };

    public Task<List<NhanVien>> TimAsync(string? tuKhoa, int phongBanId, bool caNghiViec, DateTime homNay)
    {
        var mau = "%" + (tuKhoa ?? "").Trim().Replace("\\", "\\\\").Replace("%", "\\%")
            .Replace("_", "\\_").Replace("[", "\\[") + "%";
        return db.DocAsync(CauChon + """

             WHERE (nv.HoTen LIKE @mau ESCAPE '\' OR nv.MaNV LIKE @mau ESCAPE '\')
               AND (@pb = 0 OR nv.PhongBanId = @pb)
               AND (@ca = 1 OR nv.NgayNghiViec IS NULL OR nv.NgayNghiViec >= @nay)
             ORDER BY nv.MaNV
            """, Chuyen, ("mau", mau), ("pb", phongBanId), ("ca", caNghiViec ? 1 : 0), ("nay", homNay));
    }

    /// <summary>Nhân viên có ít nhất một ngày làm việc trong khoảng thời gian.</summary>
    public Task<List<NhanVien>> TrongKhoangAsync(DateTime tu, DateTime den) => db.DocAsync(CauChon + """

         WHERE nv.NgayVaoLam <= @den AND (nv.NgayNghiViec IS NULL OR nv.NgayNghiViec >= @tu)
         ORDER BY nv.MaNV
        """, Chuyen, ("tu", tu), ("den", den));

    public async Task<NhanVien?> LayAsync(int id) =>
        (await db.DocAsync(CauChon + " WHERE nv.Id = @id", Chuyen, ("id", id))).FirstOrDefault();

    public async Task<bool> TrungMaAsync(string ma, int truId) =>
        await db.SoAsync("SELECT COUNT(*) FROM NhanVien WHERE MaNV = @ma AND Id <> @id", ("ma", ma), ("id", truId)) > 0;

    public Task LuuAsync(NhanVien n)
    {
        (string, object?)[] ts =
        [
            ("id", n.Id), ("ma", n.MaNV), ("ten", n.HoTen.Trim()), ("gt", n.GioiTinh), ("sinh", n.NgaySinh),
            ("dt", n.DienThoai), ("email", n.Email), ("dc", n.DiaChi ?? ""), ("pb", n.PhongBanId),
            ("cv", n.ChucVuId), ("vao", n.NgayVaoLam), ("nghi", n.NgayNghiViec), ("luong", n.LuongCoBan)
        ];
        return db.ThucThiAsync(n.Id == 0
            ? """
              INSERT INTO NhanVien (MaNV, HoTen, GioiTinh, NgaySinh, DienThoai, Email, DiaChi,
                                    PhongBanId, ChucVuId, NgayVaoLam, NgayNghiViec, LuongCoBan)
              VALUES (@ma, @ten, @gt, @sinh, @dt, @email, @dc, @pb, @cv, @vao, @nghi, @luong)
              """
            : """
              UPDATE NhanVien SET MaNV = @ma, HoTen = @ten, GioiTinh = @gt, NgaySinh = @sinh, DienThoai = @dt,
                  Email = @email, DiaChi = @dc, PhongBanId = @pb, ChucVuId = @cv, NgayVaoLam = @vao,
                  NgayNghiViec = @nghi, LuongCoBan = @luong
              WHERE Id = @id
              """, ts);
    }
}
