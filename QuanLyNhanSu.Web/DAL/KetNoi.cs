using System.Data.Common;

namespace QuanLyNhanSu.DAL;

/// <summary>
/// Kết nối ADO.NET dùng chung trong một yêu cầu. Mọi lệnh đều dùng tham số,
/// không ghép dữ liệu người dùng vào câu lệnh SQL.
/// </summary>
public sealed class KetNoi(DbProviderFactory nhaCungCap, string chuoiKetNoi) : IAsyncDisposable
{
    private DbConnection? _ketNoi;
    private DbTransaction? _giaoDich;

    private async Task<DbCommand> TaoLenhAsync(string sql, (string Ten, object? GiaTri)[] thamSo)
    {
        if (_ketNoi == null)
        {
            _ketNoi = nhaCungCap.CreateConnection()!;
            _ketNoi.ConnectionString = chuoiKetNoi;
            await _ketNoi.OpenAsync();
        }
        var lenh = _ketNoi.CreateCommand();
        lenh.CommandText = sql;
        lenh.Transaction = _giaoDich;
        foreach (var (ten, giaTri) in thamSo)
        {
            var ts = lenh.CreateParameter();
            ts.ParameterName = "@" + ten;
            ts.Value = giaTri ?? DBNull.Value;
            lenh.Parameters.Add(ts);
        }
        return lenh;
    }

    public async Task<List<T>> DocAsync<T>(string sql, Func<DbDataReader, T> chuyen,
        params (string, object?)[] thamSo)
    {
        await using var lenh = await TaoLenhAsync(sql, thamSo);
        await using var doc = await lenh.ExecuteReaderAsync();
        var kq = new List<T>();
        while (await doc.ReadAsync())
            kq.Add(chuyen(doc));
        return kq;
    }

    public async Task<int> ThucThiAsync(string sql, params (string, object?)[] thamSo)
    {
        await using var lenh = await TaoLenhAsync(sql, thamSo);
        return await lenh.ExecuteNonQueryAsync();
    }

    public async Task<int> SoAsync(string sql, params (string, object?)[] thamSo)
    {
        await using var lenh = await TaoLenhAsync(sql, thamSo);
        var v = await lenh.ExecuteScalarAsync();
        return v is null or DBNull ? 0 : Convert.ToInt32(v);
    }

    /// <summary>Chạy nhóm lệnh trong giao dịch: trọn vẹn hoặc không đổi gì.</summary>
    public async Task GiaoDichAsync(Func<Task> congViec)
    {
        if (_giaoDich != null)
        {
            await congViec();
            return;
        }
        await SoAsync("SELECT 1");                     // bảo đảm kết nối đã mở
        _giaoDich = await _ketNoi!.BeginTransactionAsync();
        try
        {
            await congViec();
            await _giaoDich.CommitAsync();
        }
        catch
        {
            await _giaoDich.RollbackAsync();
            throw;
        }
        finally
        {
            await _giaoDich.DisposeAsync();
            _giaoDich = null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_ketNoi != null) await _ketNoi.DisposeAsync();
    }
}

public static class DocCot
{
    public static bool Rong(this DbDataReader r, string cot) => r.IsDBNull(r.GetOrdinal(cot));
    public static string Chuoi(this DbDataReader r, string cot) => Convert.ToString(r[cot]) ?? "";
    public static int So(this DbDataReader r, string cot) => Convert.ToInt32(r[cot]);
    public static decimal ThapPhan(this DbDataReader r, string cot) => Convert.ToDecimal(r[cot]);
    public static bool DungSai(this DbDataReader r, string cot) => Convert.ToBoolean(r[cot]);
    public static DateTime Ngay(this DbDataReader r, string cot) => Convert.ToDateTime(r[cot]);
    public static DateTime? NgayRong(this DbDataReader r, string cot) => r.Rong(cot) ? null : r.Ngay(cot);
}
