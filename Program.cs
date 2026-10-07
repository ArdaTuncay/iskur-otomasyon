// Uygulamanın başlangıç noktası: servisleri kurar, geliştirmede örnek veriyi ekler ve adres kurallarını tanımlar.
using IskurOtomasyon.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// MVC (controller + view) servislerini ekle
builder.Services.AddControllersWithViews();

// Veritabanı bağlantısı: bağlantı dizesi appsettings.Development.json'dan okunur
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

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

app.UseRouting();
app.UseAuthorization();
app.MapStaticAssets();

// Adres kuralı: /Controller/Action/Id. Adres boşsa Student > Index açılır (giriş sayfası gelene kadar).
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Student}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
