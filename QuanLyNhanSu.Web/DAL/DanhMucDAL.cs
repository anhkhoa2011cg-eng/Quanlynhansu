using QuanLyNhanSu.Models;

namespace QuanLyNhanSu.DAL;

/// <summary>Phòng ban, chức vụ và ngày lễ.</summary>
public class DanhMucDAL(KetNoi db)
{
    public Task<List<PhongBan>> PhongBanAsync() => db.DocAsync("""
        SELECT pb.Id, pb.Ma, pb.Ten, COUNT(nv.Id) AS SoNhanVien
        FROM PhongBan pb LEFT JOIN NhanVien nv ON nv.PhongBanId = pb.Id
        GROUP BY pb.Id, pb.Ma, pb.Ten ORDER BY pb.Ma
        """, r => new PhongBan { Id = r.So("Id"), Ma = r.Chuoi("Ma"), Ten = r.Chuoi("Ten"), SoNhanVien = r.So("SoNhanVien") });

    public Task<List<ChucVu>> ChucVuAsync() => db.DocAsync("""
        SELECT cv.Id, cv.Ten, cv.PhuCap, COUNT(nv.Id) AS SoNhanVien
        FROM ChucVu cv LEFT JOIN NhanVien nv ON nv.ChucVuId = cv.Id
        GROUP BY cv.Id, cv.Ten, cv.PhuCap ORDER BY cv.PhuCap DESC
        """, r => new ChucVu { Id = r.So("Id"), Ten = r.Chuoi("Ten"), PhuCap = r.ThapPhan("PhuCap"), SoNhanVien = r.So("SoNhanVien") });

    public async Task<bool> TrungPhongBanAsync(PhongBan p) =>
        await db.SoAsync("SELECT COUNT(*) FROM PhongBan WHERE Ma = @ma AND Id <> @id", ("ma", p.Ma), ("id", p.Id)) > 0;

    public async Task<bool> TrungChucVuAsync(ChucVu c) =>
        await db.SoAsync("SELECT COUNT(*) FROM ChucVu WHERE Ten = @ten AND Id <> @id", ("ten", c.Ten.Trim()), ("id", c.Id)) > 0;

    public Task LuuPhongBanAsync(PhongBan p) => db.ThucThiAsync(p.Id == 0
        ? "INSERT INTO PhongBan (Ma, Ten) VALUES (@ma, @ten)"
        : "UPDATE PhongBan SET Ma = @ma, Ten = @ten WHERE Id = @id", ("ma", p.Ma), ("ten", p.Ten.Trim()), ("id", p.Id));

    public Task LuuChucVuAsync(ChucVu c) => db.ThucThiAsync(c.Id == 0
        ? "INSERT INTO ChucVu (Ten, PhuCap) VALUES (@ten, @pc)"
        : "UPDATE ChucVu SET Ten = @ten, PhuCap = @pc WHERE Id = @id", ("ten", c.Ten.Trim()), ("pc", c.PhuCap), ("id", c.Id));

    /// <summary>Chỉ xóa khi không còn nhân viên nào tham chiếu; trả về số dòng đã xóa.</summary>
    public Task<int> XoaPhongBanAsync(int id) => db.ThucThiAsync(
        "DELETE FROM PhongBan WHERE Id = @id AND NOT EXISTS (SELECT 1 FROM NhanVien WHERE PhongBanId = @id)", ("id", id));

    public Task<int> XoaChucVuAsync(int id) => db.ThucThiAsync(
        "DELETE FROM ChucVu WHERE Id = @id AND NOT EXISTS (SELECT 1 FROM NhanVien WHERE ChucVuId = @id)", ("id", id));

    public Task<List<NgayLe>> NgayLeAsync(DateTime tu, DateTime den) => db.DocAsync(
        "SELECT Ngay, Ten FROM NgayLe WHERE Ngay BETWEEN @tu AND @den ORDER BY Ngay",
        r => new NgayLe(r.Ngay("Ngay").Date, r.Chuoi("Ten")), ("tu", tu), ("den", den));

    public Task ThemNgayLeAsync(NgayLe n) => db.GiaoDichAsync(async () =>
    {
        await XoaNgayLeAsync(n.Ngay);
        await db.ThucThiAsync("INSERT INTO NgayLe (Ngay, Ten) VALUES (@ngay, @ten)", ("ngay", n.Ngay), ("ten", n.Ten));
    });

    public Task XoaNgayLeAsync(DateTime ngay) => db.ThucThiAsync("DELETE FROM NgayLe WHERE Ngay = @ngay", ("ngay", ngay));
}
