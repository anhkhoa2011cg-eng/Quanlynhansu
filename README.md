# Hệ thống Quản lý nhân sự và tính lương cơ bản

Bài tập lớn môn **Công nghệ C# và .NET**, Trường Đại học Thành Đô.
Ứng dụng web viết bằng C#, ASP.NET Core MVC (.NET 10) và SQL Server.

## Chức năng

- **Nhân viên:** chấm công, gửi đơn nghỉ, xem công và phiếu lương của mình
- **Nhân sự:** quản lý hồ sơ, danh mục, bảng công, duyệt đơn nghỉ, thưởng và khấu trừ, tính và chốt lương, xuất bảng lương
- **Quản trị:** mọi quyền của Nhân sự và quản lý tài khoản

## Hình ảnh

| Tổng quan | Bảng công |
|---|---|
| ![Tổng quan](docs/anh/tong-quan.png) | ![Bảng công](docs/anh/bang-cong.png) |

| Bảng lương | Phiếu lương |
|---|---|
| ![Bảng lương](docs/anh/bang-luong.png) | ![Phiếu lương](docs/anh/phieu-luong.png) |

## Cài đặt

Cần có .NET SDK 10, SQL Server (Express trở lên) và SQL Server Management Studio (SSMS).

1. Bấm **Code > Download ZIP** và giải nén.
2. Mở SSMS, kết nối tới máy chủ (thường là `.\SQLEXPRESS`).
3. Chạy lần lượt `Database/01_TaoBang.sql` và `Database/02_DuLieuMau.sql`. Lưu ý: tệp 01 xóa các bảng cũ cùng tên trong cơ sở dữ liệu `QuanLyNhanSu` rồi tạo lại.
4. Nếu tên máy chủ khác, sửa chuỗi kết nối trong `QuanLyNhanSu.Web/appsettings.json`.
5. Mở `QuanLyNhanSu.sln`, đặt `QuanLyNhanSu.Web` làm project khởi động và nhấn F5. Lần đầu cần Internet để tải thư viện.
6. Mở http://localhost:5080

## Tài khoản dùng thử

| Vai trò | Tên đăng nhập | Mật khẩu |
|---|---|---|
| Quản trị | admin | admin123 |
| Nhân sự | nhansu | nhansu123 |
| Nhân viên | nv002 đến nv010 | nhanvien123 |

Tài khoản và dữ liệu nhân viên đều là dữ liệu mẫu, hư cấu. Khi sử dụng thật cần đổi mật khẩu.

## Cấu trúc

| Thư mục | Nội dung |
|---|---|
| `Database/` | Tệp tạo cơ sở dữ liệu và dữ liệu mẫu |
| `QuanLyNhanSu.Web/Controllers`, `Views` | Lớp giao diện |
| `QuanLyNhanSu.Web/BLL` | Lớp nghiệp vụ |
| `QuanLyNhanSu.Web/DAL` | Lớp truy cập dữ liệu |
| `QuanLyNhanSu.KiemThu/` | Bộ kiểm thử quy tắc tính lương |

Chạy kiểm thử: `dotnet run --project QuanLyNhanSu.KiemThu`
