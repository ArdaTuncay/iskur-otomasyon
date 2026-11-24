// Uygulamanın başlangıç noktası: servisleri kurar, ilk kurulum verisini ekler ve adres kurallarını tanımlar.
using System.Threading.RateLimiting;
using IskurOtomasyon.Data;
using IskurOtomasyon.Filters;
using IskurOtomasyon.Obis;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Demo, Production ortamında da derleme çıktısından (publish edilmeden) çalışır. CSS/JS'nin sıkıştırılmış kopyaları
// obj klasöründedir ve ASP.NET Core onları sadece Development'ta kendiliğinden bulur; bu satır her ortamda bulmasını sağlar.
// (Olmadan tarayıcı sıkıştırılmış CSS istediğinde boş cevap gelir ve sayfa stilsiz görünür.)
builder.WebHost.UseStaticWebAssets();

// MVC (controller + view) servislerini ekle. Filtre: kayıt formunu doldurmamış öğrenci, öğrenci sayfaları yerine
// kayıt formuna yönlendirilir (Filters/RegistrationRequiredFilter.cs)
builder.Services.AddControllersWithViews(options => options.Filters.Add<RegistrationRequiredFilter>());

// Giriş modu (Obis/AuthMode.cs): "Kayıtlı" (yerel şifre) ya da "OBİS'li". Her modun kendi veritabanı vardır, birbirini bozmaz.
var authMode = AuthMode.From(builder.Configuration);
builder.Services.AddSingleton(authMode);

// Veritabanı bağlantısı: bağlantı dizesi appsettings.{Ortam}.json'dan, moda göre (DefaultConnection / ObisConnection)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString(authMode.ConnectionName)));

// OBİS bağlantısı: gerçek API gelene kadar sahte OBİS (Obis:Client = "Fake"). Gerçek API'nin belgeleri gelince
// HttpObisClient yazılıp "Http" ile seçilecek; şimdilik "Http" seçilirse uygulama açılışta açıklayan bir hatayla durur.
var obisClient = builder.Configuration["Obis:Client"] ?? "Fake";
if (obisClient != "Fake") throw new InvalidOperationException($"Obis:Client \"{obisClient}\" henüz yok; gerçek OBİS API'si gelene kadar \"Fake\" kullanılır.");
builder.Services.AddSingleton<IObisClient, FakeObisClient>();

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

// İlk kurulum (her ortamda): eksikse ayarlar, bölümler, birimler, aktif dönem ve ilk personel eklenir (Data/SetupSeeder.cs)
// Setup:SampleStudents açıksa demo verisi de eklenir: hiç öğrenci yoksa 20 örnek öğrenci, 101–120 (Data/SampleStudentsSeeder.cs),
// hiç bölüm başkanı/danışman yoksa örnek bölüm başkanı ve danışman (Data/SampleStaffSeeder.cs)
using (var scope = app.Services.CreateScope())   // DbContext "scoped" olduğu için kısa bir kapsam açılır
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    SetupSeeder.Run(db, app.Configuration, app.Logger);
    if (app.Configuration.GetValue<bool>("Setup:SampleStudents"))
    {
        SampleStudentsSeeder.Run(db, app.Configuration, app.Logger, DateOnly.FromDateTime(DateTime.Now));
        SampleStaffSeeder.Run(db, app.Configuration, app.Logger);   // öğrencilerden sonra: Elif'e danışman atanır
    }
}

// Üretimde hata ayrıntısı yerine hata sayfası gösterilir. HSTS başlığı sadece HTTPS isteklerine eklenir; demo HTTP ile
// (http://0.0.0.0:5166) çalışır, HTTPS'e yönlendirme yoktur. Cookie'ler isteğe uyar: HTTP'de "Secure" bayrağı konmaz.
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
