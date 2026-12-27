using QuanLyNhanSu.Models;

namespace QuanLyNhanSu.DAL;

public class ChamCongDAL(KetNoi db)
{
    public Task<List<ChamCong>> LayAsync(DateTime tu, DateTime den, int nhanVienId = 0) => db.DocAsync("""
        SELECT NhanVienId, Ngay, GioVao, GioRa FROM ChamCong
        WHERE Ngay BETWEEN @tu AND @den AND (@nv = 0 OR NhanVienId = @nv) ORDER BY Ngay
        """, r => new ChamCong
        {
            NhanVienId = r.So("NhanVienId"), Ngay = r.Ngay("Ngay").Date,
            GioVao = r.Ngay("GioVao"), GioRa = r.NgayRong("GioRa")
        }, ("tu", tu), ("den", den), ("nv", nhanVienId));

    /// <summary>Cập nhật nếu đã có bản ghi trong ngày, ngược lại thì thêm mới.</summary>
    public Task LuuAsync(ChamCong c) => db.GiaoDichAsync(async () =>
    {
        (string, object?)[] ts = [("nv", c.NhanVienId), ("ngay", c.Ngay), ("vao", c.GioVao), ("ra", c.GioRa)];
        var soDong = await db.ThucThiAsync(
            "UPDATE ChamCong SET GioVao = @vao, GioRa = @ra WHERE NhanVienId = @nv AND Ngay = @ngay", ts);
        if (soDong == 0)
            await db.ThucThiAsync(
                "INSERT INTO ChamCong (NhanVienId, Ngay, GioVao, GioRa) VALUES (@nv, @ngay, @vao, @ra)", ts);
    });

    public Task XoaAsync(int nhanVienId, DateTime ngay) => db.ThucThiAsync(
        "DELETE FROM ChamCong WHERE NhanVienId = @nv AND Ngay = @ngay", ("nv", nhanVienId), ("ngay", ngay));
}
