using QuanLyNhanSu.BLL;
using QuanLyNhanSu.Models;

// Bộ kiểm thử quy tắc tính công, tính lương, phép năm và mật khẩu. Chạy: dotnet run --project QuanLyNhanSu.KiemThu
int dat = 0, truot = 0;
void Ca(string ten, object mongDoi, object thucTe)
{
    var ok = mongDoi.Equals(thucTe);
    if (ok) dat++; else truot++;
    Console.WriteLine($"{(ok ? "[ĐẠT]  " : "[TRƯỢT]")} {ten}{(ok ? "" : $": mong đợi {mongDoi}, nhận {thucTe}")}");
}
Console.OutputEncoding = System.Text.Encoding.UTF8;

var ts = new ThamSoLuong();
DateTime N(int ngay, int gio = 0, int phut = 0) => new(2026, 11, ngay, gio, phut, 0);
ChamCong Cong(int ngay, int gioRa = 17) => new() { Ngay = N(ngay), GioVao = N(ngay, 8), GioRa = N(ngay, gioRa) };
Dictionary<DateTime, ChamCong> DuThang(params int[] bo) => Enumerable.Range(1, 30)
    .Where(n => !BoTinhLuong.CuoiTuan(N(n)) && !bo.Contains(n)).ToDictionary(n => N(n), n => Cong(n));
KetQuaLuong Tinh(Dictionary<DateTime, ChamCong> cong, decimal thuong = 0, decimal khauTru = 0, int[]? phep = null,
    int[]? le = null, DateTime? vaoLam = null, decimal luong = 21_000_000, decimal phuCap = 0) => BoTinhLuong.Tinh(new DauVaoLuong
    {
        Thang = 11, Nam = 2026, LuongCoBan = luong, PhuCap = phuCap, NgayVaoLam = vaoLam ?? new(2020, 1, 1), ChamCong = cong,
        NgayPhep = (phep ?? []).Select(n => N(n)).ToHashSet(), NgayLe = (le ?? []).Select(n => N(n)).ToHashSet(),
        Thuong = thuong, KhauTru = khauTru
    }, ts);

// Tháng 11/2026 có 21 ngày công chuẩn, lương 21 triệu nên mỗi công đúng 1 triệu
Ca("Công chuẩn tháng 11/2026 là 21 ngày", 21, BoTinhLuong.CongChuan(11, 2026));
Ca("8:00-17:00 được 1 công, không làm thêm", (1m, 0m), BoTinhLuong.TinhCong(N(2, 8), N(2, 17), false));
Ca("8:00-12:00 được nửa công", (0.5m, 0m), BoTinhLuong.TinhCong(N(2, 8), N(2, 12), false));
Ca("8:00-19:40 có 2,5 giờ làm thêm", (1m, 2.5m), BoTinhLuong.TinhCong(N(2, 8), N(2, 19, 40), false));
Ca("Chưa chấm giờ ra thì chưa có công", (0m, 0m), BoTinhLuong.TinhCong(N(2, 8), null, false));
Ca("Làm 4 giờ ngày nghỉ tính hết là làm thêm", (0m, 4m), BoTinhLuong.TinhCong(N(7, 8), N(7, 12), true));

var du = Tinh(DuThang(), phuCap: 2_100_000);
Ca("Đủ công: lương công bằng lương cơ bản", 21_000_000m, du.LuongCong);
Ca("Đủ công: thực lĩnh = lương + phụ cấp - 10,5% bảo hiểm", 20_895_000m, du.ThucLinh);
Ca("Nghỉ 2 ngày không phép bị trừ 2 công", 19_000_000m, Tinh(DuThang(2, 3)).LuongCong);
Ca("Nghỉ 2 ngày phép năm vẫn đủ lương", 21_000_000m, Tinh(DuThang(2, 3), phep: [2, 3]).LuongCong);
Ca("Có phép nhưng vẫn đi làm không được tính hai công", 21m, Tinh(DuThang(), phep: [2]).CongHuongLuong);
Ca("Ngày lễ không đi làm vẫn hưởng lương", 21_000_000m, Tinh(DuThang(2), le: [2]).LuongCong);

var them = DuThang();
them[N(4)] = Cong(4, 19);                                        // 2 giờ ngày thường
them[N(7)] = new() { Ngay = N(7), GioVao = N(7, 8), GioRa = N(7, 12) };   // 4 giờ thứ Bảy
Ca("Làm thêm: (2 x 150% + 4 x 200%) x lương giờ", 1_375_000m, Tinh(them).TienLamThem);
Ca("Làm 8 giờ ngày lễ được trả thêm 300%", 3_000_000m, Tinh(DuThang(), le: [2]).TienLamThem);
Ca("Vào làm giữa tháng chỉ tính từ ngày vào", 11m, Tinh(DuThang(), vaoLam: N(16)).CongHuongLuong);
Ca("Không hưởng lương 14 ngày thì không đóng bảo hiểm", 0m, Tinh(DuThang([.. Enumerable.Range(1, 19)])).BaoHiem);
Ca("Lương vượt trần chỉ đóng bảo hiểm trên mức trần", 5_313_000m, Tinh(DuThang(), luong: 63_000_000).BaoHiem);

var tru = Tinh(DuThang(), khauTru: 10_000_000);
Ca("Khấu trừ tối đa 30% lương sau bảo hiểm", 5_638_500m, tru.KhauTru);
Ca("Phần khấu trừ vượt mức được ghi lại", 4_361_500m, tru.KhauTruConLai);
Ca("Thưởng được cộng vào thu nhập", 22_000_000m, Tinh(DuThang(), thuong: 1_000_000).TongThuNhap);

Ca("Phép năm: đủ 1 năm được 12 ngày", 12, NghiPhepBLL.SoNgayPhepNam(new(2024, 4, 1), 2026));
Ca("Phép năm: thêm 1 ngày sau 5 năm", 13, NghiPhepBLL.SoNgayPhepNam(new(2021, 5, 4), 2026));
Ca("Phép năm: năm đầu tính theo số tháng", 1, NghiPhepBLL.SoNgayPhepNam(new(2026, 11, 16), 2026));
var bam = MatKhau.Bam("matkhau123");
Ca("Mật khẩu đúng được chấp nhận, sai bị từ chối", (true, false), (MatKhau.KiemTra("matkhau123", bam), MatKhau.KiemTra("matkhau124", bam)));
Console.WriteLine($"\nTổng: {dat + truot} ca, đạt {dat}, trượt {truot}");
return truot == 0 ? 0 : 1;
