using System.Security.Cryptography;

namespace QuanLyNhanSu.BLL;

/// <summary>Băm mật khẩu bằng PBKDF2-SHA256 với muối ngẫu nhiên. Dạng lưu: vòng lặp.muối.băm</summary>
public static class MatKhau
{
    private const int VongLap = 210_000, DoDaiMuoi = 16, DoDaiBam = 32;

    public static string Bam(string matKhau)
    {
        var muoi = RandomNumberGenerator.GetBytes(DoDaiMuoi);
        var bam = Rfc2898DeriveBytes.Pbkdf2(
            matKhau, muoi, VongLap, HashAlgorithmName.SHA256, DoDaiBam);
        return string.Join('.', VongLap,
            Convert.ToBase64String(muoi), Convert.ToBase64String(bam));
    }

    public static bool KiemTra(string matKhau, string daLuu)
    {
        var p = daLuu.Split('.');
        if (p.Length != 3) return false;
        var bam = Convert.FromBase64String(p[2]);
        var thu = Rfc2898DeriveBytes.Pbkdf2(
            matKhau, Convert.FromBase64String(p[1]), int.Parse(p[0]),
            HashAlgorithmName.SHA256, bam.Length);
        return CryptographicOperations.FixedTimeEquals(bam, thu);
    }
}
