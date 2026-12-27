using System.Data.Common;
using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using QuanLyNhanSu.BLL;
using QuanLyNhanSu.DAL;
using QuanLyNhanSu.Models;

// Đọc dữ liệu biểu mẫu theo một chuẩn cố định; phần hiển thị kiểu Việt Nam nằm trong lớp DinhDang
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);
var dv = builder.Services;

dv.AddSingleton<DbProviderFactory>(SqlClientFactory.Instance);
dv.AddSingleton(TimeProvider.System);
dv.AddScoped(sp => new KetNoi(sp.GetRequiredService<DbProviderFactory>(),
    builder.Configuration.GetConnectionString("QuanLyNhanSu")!));
dv.Configure<ThamSoLuong>(builder.Configuration.GetSection("TinhLuong"));

dv.AddScoped<NhanVienDAL>().AddScoped<DanhMucDAL>().AddScoped<ChamCongDAL>()
  .AddScoped<NghiPhepDAL>().AddScoped<LuongDAL>().AddScoped<TaiKhoanDAL>();
dv.AddScoped<LuongBLL>().AddScoped<NghiPhepBLL>().AddScoped<ChamCongBLL>();

dv.AddControllersWithViews(o =>
{
    o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;   // chỉ dùng [Required] ghi rõ
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());      // chống giả mạo yêu cầu (CSRF)
    var tb = o.ModelBindingMessageProvider;
    tb.SetValueMustNotBeNullAccessor(_ => "Không được để trống");
    tb.SetAttemptedValueIsInvalidAccessor((v, _) => $"Giá trị '{v}' không hợp lệ");
    tb.SetValueIsInvalidAccessor(v => $"Giá trị '{v}' không hợp lệ");
    tb.SetValueMustBeANumberAccessor(_ => "Phải là số");
});

dv.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.LoginPath = "/TaiKhoan/DangNhap";
    o.AccessDeniedPath = "/TaiKhoan/KhongCoQuyen";
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
    o.Events.OnValidatePrincipal = async nc =>       // tài khoản bị khóa sẽ mất phiên ngay
    {
        var id = int.Parse(nc.Principal!.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var tk = await nc.HttpContext.RequestServices.GetRequiredService<TaiKhoanDAL>().LayAsync(id);
        if (tk is not { HoatDong: true } || !nc.Principal!.IsInRole(tk.VaiTro))
        {
            nc.RejectPrincipal();
            await nc.HttpContext.SignOutAsync();
        }
    };
});
// Mọi trang đều cần đăng nhập, trừ nơi ghi rõ [AllowAnonymous]
dv.AddAuthorizationBuilder().SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

dv.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.OnRejected = async (nc, huy) =>
    {
        nc.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        await nc.HttpContext.Response.WriteAsync("Bạn đăng nhập quá nhiều lần. Hãy thử lại sau 1 phút.", huy);
    };
    o.AddPolicy("dang-nhap", http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/TrangChu/Loi");
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("mac_dinh", "{controller=TrangChu}/{action=Index}/{id?}");
app.Run();
