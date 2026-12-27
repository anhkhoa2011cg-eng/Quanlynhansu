namespace QuanLyNhanSu.BLL;

/// <summary>Vi phạm quy tắc nghiệp vụ; thông báo được hiển thị cho người dùng.</summary>
public class LoiNghiepVu(string thongBao) : Exception(thongBao);
