using System.Data.Common;
using QuanLyNhanSu.Models;

namespace QuanLyNhanSu.DAL;

public class TaiKhoanDAL(KetNoi db)
{
    private const string CauChon =
        "SELECT tk.*, COALESCE(nv.HoTen, tk.TenDangNhap) AS HoTen FROM TaiKhoan tk LEFT JOIN NhanVien nv ON nv.Id = tk.NhanVienId ";

    private static TaiKhoan Chuyen(DbDataReader r) => new()
    {
        Id = r.So("Id"), TenDangNhap = r.Chuoi("TenDangNhap"), MatKhauBam = r.Chuoi("MatKhauBam"),
        VaiTro = r.Chuoi("VaiTro"), NhanVienId = r.Rong("NhanVienId") ? null : r.So("NhanVienId"),
        HoTen = r.Chuoi("HoTen"), HoatDong = r.DungSai("HoatDong")
    };

    public Task<List<TaiKhoan>> TatCaAsync() => db.DocAsync(CauChon + "ORDER BY tk.TenDangNhap", Chuyen);

    public async Task<TaiKhoan?> TheoTenAsync(string ten) =>
        (await db.DocAsync(CauChon + "WHERE tk.TenDangNhap = @ten", Chuyen, ("ten", ten))).FirstOrDefault();

    public async Task<TaiKhoan?> LayAsync(int id) =>
        (await db.DocAsync(CauChon + "WHERE tk.Id = @id", Chuyen, ("id", id))).FirstOrDefault();

    public Task ThemAsync(TaiKhoan t) => db.ThucThiAsync("""
        INSERT INTO TaiKhoan (TenDangNhap, MatKhauBam, VaiTro, NhanVienId, HoatDong) VALUES (@ten, @mk, @vt, @nv, 1)
        """, ("ten", t.TenDangNhap), ("mk", t.MatKhauBam), ("vt", t.VaiTro), ("nv", t.NhanVienId));

    public Task DoiMatKhauAsync(int id, string bam) =>
        db.ThucThiAsync("UPDATE TaiKhoan SET MatKhauBam = @mk WHERE Id = @id", ("mk", bam), ("id", id));

    public Task DoiHoatDongAsync(int id, bool hoatDong) =>
        db.ThucThiAsync("UPDATE TaiKhoan SET HoatDong = @hd WHERE Id = @id", ("hd", hoatDong), ("id", id));
}
