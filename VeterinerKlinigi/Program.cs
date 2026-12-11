using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

var builder = WebApplication.CreateBuilder(args);

// User-Secrets i�indeki SQL Server ba�lant� dizesini okur
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("DefaultConnection bulunamad�.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));
// Identity ve Rol y�netimi (Admin �ifresi 'sau' olabilmesi i�in �ifre kural� esnetildi)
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
builder.Services.AddScoped<VeterinerKlinigi.Services.IKlinikServisi, VeterinerKlinigi.Services.KlinikServisi>();
builder.Services.AddScoped<VeterinerKlinigi.Services.IMcpTokenService, VeterinerKlinigi.Services.McpTokenService>();
builder.Services.AddScoped<VeterinerKlinigi.Services.IMcpSunucuServisi, VeterinerKlinigi.Services.McpSunucuServisi>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication(); // Kimlik do�rulama (�nce kim oldu�unu do�rular)
app.UseAuthorization();  // Yetkilendirme (Sonra yetkisine bakar)

app.MapStaticAssets();

app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();
// Uygulama ba�larken roller, Admin hesab� ve klinik bilgisi yoksa otomatik olu�turur
await DbSeeder.SeedAsync(app.Services);
await DemoVeriSeeder.SeedDemoAsync(app.Services);

app.Run();

