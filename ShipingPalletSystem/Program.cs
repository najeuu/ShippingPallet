//using Microsoft.AspNetCore.Authentication;
//using Microsoft.AspNetCore.Server.IISIntegration;
//using Microsoft.EntityFrameworkCore;
//using ShippingPalletSystem.Data;
//using ShippingPalletSystem.Services;

//var builder = WebApplication.CreateBuilder(args);

//// ==================== WINDOWS AUTHENTICATION ====================
//// IIS Integration untuk Windows Auth (wajib kalau deploy ke IIS)
//// Kalau pakai Kestrel saja (development), cukup Negotiate
//builder.Services.AddAuthentication(IISDefaults.AuthenticationScheme);
//// Alternatif kalau pakai Kestrel langsung:
//// builder.Services.AddAuthentication(NegotiateDefaults.AuthenticationScheme);

//// ==================== AUTHORIZATION (default) ====================
//builder.Services.AddAuthorization();

//// ==================== SESSION ====================
//builder.Services.AddDistributedMemoryCache();
//builder.Services.AddSession(options =>
//{
//    options.IdleTimeout = TimeSpan.FromMinutes(30);
//    options.Cookie.HttpOnly = true;
//    options.Cookie.IsEssential = true;
//    options.Cookie.Name = ".ShippingPallet.Session";
//});

//// ==================== DATABASE & SERVICES ====================
//builder.Services.AddControllersWithViews();

//builder.Services.AddDbContext<ApplicationDbContext>(options =>
//    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

//builder.Services.AddScoped<IPalletService, PalletService>();
//builder.Services.AddScoped<IReportService, ReportService>();

//// ==================== BUILD APP ====================
//var app = builder.Build();

//// ==================== PIPELINE ====================
//if (!app.Environment.IsDevelopment())
//{
//    app.UseExceptionHandler("/Home/Error");
//    app.UseHsts();
//}

//app.UseHttpsRedirection();
//app.UseStaticFiles();
//app.UseRouting();

//// URUTAN SANGAT PENTING!
//app.UseAuthentication();    // Windows Authentication dulu
//app.UseAuthorization();     // Authorization (meskipun kita pakai custom filter, tetap perlu)
//app.UseSession();           // Session setelah auth

//// Kalau kamu masih punya middleware UseEmployeeValidation() dari kode lama, HAPUS!
//// Karena sekarang semua validasi ada di AuthorizationHandlerAttribute
//// app.UseEmployeeValidation();  // <-- HAPUS BARIS INI!

//app.MapControllerRoute(
//    name: "default",
//    pattern: "{controller=Loading}/{action=Index}/{id?}");
//// Ubah ke Index biar lebih aman, atau tetap QuickScan kalau memang mau langsung scan
//// pattern: "{controller=Loading}/{action=QuickScan}/{id?}"

//app.Run();

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Server.IISIntegration; // WAJIB BUAT IISDefaults
using Microsoft.EntityFrameworkCore;
using ShippingPalletSystem.Data;
using ShippingPalletSystem.Services;

var builder = WebApplication.CreateBuilder(args);

// ==================== WINDOWS AUTHENTICATION — CARA PALING STABIL & JALAN DI SEMUA TEMPAT ====================
builder.Services.AddAuthentication(IISDefaults.AuthenticationScheme); // Ini yang bikin DOMAIN\username muncul!
builder.Services.AddAuthorization(); // Wajib ada

// ==================== SESSION CONFIGURATION ====================
builder.Services.AddDistributedMemoryCache(); // Required untuk session
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30); // Session timeout 30 menit
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = ".ShippingPallet.Session"; // Custom cookie name
});

// ==================== SERVICES KAMU ====================
builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IPalletService, PalletService>();
builder.Services.AddScoped<IReportService, ReportService>();

var app = builder.Build();

// ==================== PIPELINE — URUTAN HARUS BENAR ====================
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// URUTAN INI WAJIB & JANGAN DIBALIK!
app.UseAuthentication();  // Harus sebelum UseAuthorization
app.UseAuthorization();
app.UseSession();         // ? TAMBAH INI! Harus setelah UseAuthorization, sebelum MapControllerRoute

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Loading}/{action=Index}/{id?}");

app.Run();