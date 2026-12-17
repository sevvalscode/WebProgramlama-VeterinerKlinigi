using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

var builder = WebApplication.CreateBuilder(args);

// User-Secrets içindeki SQL Server bağlantı dizesini okur
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("DefaultConnection bulunamadı.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

// Identity ve Rol yönetimi (Admin şifresi 'sau' olabilmesi için şifre kuralı esnetildi)
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = false;
    options.Password.RequiredLength = 3;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

builder.Services.AddControllersWithViews();

builder.Services.AddScoped<IKlinikServisi, KlinikServisi>();
builder.Services.AddScoped<ITriyajServisi, TriyajServisi>();
builder.Services.AddScoped<IFotografServisi, FotografServisi>();
builder.Services.AddScoped<IVeterinerServisi, VeterinerServisi>();
builder.Services.AddScoped<IRandevuServisi, RandevuServisi>();
builder.Services.AddScoped<IMcpTokenService, McpTokenService>();
builder.Services.AddScoped<IMcpSunucuServisi, McpSunucuServisi>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication(); // Kimlik doğrulama (önce kim olduğunu doğrular)
app.UseAuthorization();  // Yetkilendirme (sonra yetkisine bakar)

app.MapStaticAssets();

app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Uygulama başlarken roller, Admin hesabı, klinik ve temel hizmetler her ortamda oluşturulur
await DbSeeder.SeedAsync(app.Services);

// Örnek hekim/üye/evcil hayvan/randevu verileri yalnızca geliştirme ortamında eklenir
if (app.Environment.IsDevelopment())
{
    await DemoVeriSeeder.SeedDemoAsync(app.Services);
}

app.Run();
