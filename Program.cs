// Uygulamanın başlangıç noktası: servisleri kurar, geliştirmede örnek veriyi ekler ve adres kurallarını tanımlar.
using System.Threading.RateLimiting;
using IskurOtomasyon.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// MVC (controller + view) servislerini ekle
builder.Services.AddControllersWithViews();

// Veritabanı bağlantısı: bağlantı dizesi appsettings.Development.json'dan okunur
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Giriş: cookie authentication. Girişsiz ya da yetkisiz kullanıcı giriş sayfasına yönlendirilir.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/Login";
    });

// Çalışma günü hatırlatma maillerini her akşam gönderen arka plan servisi (Data/ReminderService.cs)
builder.Services.AddHostedService<ReminderService>();

// Deneme sınırı (ASP.NET Core'un kendi özelliği, ek paket yok): aynı IP adresinden dakikada en fazla 10 giriş /
// şifre yenileme isteği. Şifre tahminini ve mail yağdırmayı zorlaştırır. Aşılırsa 429 döner, hata sayfası açıklar.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "bilinmiyor",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

// Geliştirme ortamında, veritabanı boşsa örnek veriyi ekle (üretimde demo kullanıcı olmasın diye sadece Development)
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();   // DbContext "scoped" olduğu için kısa bir kapsam açılır
    DbSeeder.Seed(scope.ServiceProvider.GetRequiredService<AppDbContext>(), app.Configuration);
}

// Üretimde hata sayfasını göster ve tarayıcıya hep HTTPS kullanmasını söyle (HSTS)
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Gövdesiz hata cevabında (örn. 404: olmayan adres) boş sayfa yerine hata sayfası gösterilir
app.UseStatusCodePagesWithReExecute("/Home/Error", "?code={0}");

app.UseRequestLocalization("tr-TR");   // tarih ve saatler Türkçe gösterilir (Salı, 13 Ekim)
app.UseRouting();
app.UseRateLimiter();      // [EnableRateLimiting("login")] olan istekleri sayar (UseRouting'den sonra olmalı)
app.UseAuthentication();   // cookie'den "bu kim" bilgisini okur (UseAuthorization'dan önce olmalı)
app.UseAuthorization();    // [Authorize] kurallarını uygular
app.MapStaticAssets();

// Adres kuralı: /Controller/Action/Id. Adres boşsa Home > Index açılır; o da girişe ya da rolün sayfasına yönlendirir.
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
