using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using WebApplication1.Data;
using WebApplication1.Models;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls("http://*:8080");

builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddIdentity<User, IdentityRole>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    options.Password.RequireDigit = false;
    options.Password.RequiredLength = 6;
    options.Password.RequireLowercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// ===== УВЕЛИЧИВАЕМ ЛИМИТЫ ДЛЯ БОЛЬШИХ ФАЙЛОВ =====
builder.Services.Configure<FormOptions>(options =>
{
    options.ValueLengthLimit = int.MaxValue;
    options.MultipartBodyLengthLimit = 536870912; // 512 MB
    options.MemoryBufferThreshold = int.MaxValue;
});

// ===== НАСТРОЙКА KESTREL ДЛЯ БОЛЬШИХ ФАЙЛОВ =====
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 536870912; // 512 MB
});

// ===== НАСТРОЙКА EPPlus =====
ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        context.Database.EnsureCreated();
        Console.WriteLine("✅ База данных создана");

        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<User>>();

        if (!await roleManager.RoleExistsAsync("Admin"))
            await roleManager.CreateAsync(new IdentityRole("Admin"));
        if (!await roleManager.RoleExistsAsync("Guest"))
            await roleManager.CreateAsync(new IdentityRole("Guest"));

        var adminUser = await userManager.FindByNameAsync("admin");
        if (adminUser == null)
        {
            adminUser = new User { UserName = "admin", Email = "admin@example.com", FullName = "Администратор", Role = "Admin" };
            await userManager.CreateAsync(adminUser, "admin123");
            await userManager.AddToRoleAsync(adminUser, "Admin");
            Console.WriteLine("✅ Админ создан");
        }

        var guestUser = await userManager.FindByNameAsync("guest");
        if (guestUser == null)
        {
            guestUser = new User { UserName = "guest", Email = "guest@example.com", FullName = "Гость", Role = "Guest" };
            await userManager.CreateAsync(guestUser, "guest123");
            await userManager.AddToRoleAsync(guestUser, "Guest");
            Console.WriteLine("✅ Гость создан");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ Ошибка: {ex.Message}");
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

Console.WriteLine("========================================");
Console.WriteLine("🚀 ПРИЛОЖЕНИЕ ЗАПУЩЕНО!");
Console.WriteLine("👤 Админ: admin / admin123");
Console.WriteLine("👤 Гость: guest / guest123");
Console.WriteLine("========================================");

app.Run();
