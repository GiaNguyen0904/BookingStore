using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using BookStoreWeb.Data;
using BookStoreWeb.Models;
using BookStoreWeb.Areas.Identity.Data;// Add this line to import ApplicationUser

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("MyDB")
    ?? throw new InvalidOperationException("Connection string not found.");


// ======================= ADD DB CONTEXT =======================

// 👉 DB context cho nghiệp vụ (Book, Order, Category...)
builder.Services.AddDbContext<BookStoreContext>(options =>
    options.UseSqlServer(connectionString));
// ↑↑↑ GIỮ NGUYÊN (PHỤC VỤ HomeController)

// 👉 DB context cho Identity
builder.Services.AddDbContext<BookStoreWebContext>(options =>
    options.UseSqlServer(connectionString));
// ↑↑↑ 🔥 BẮT BUỘC PHẢI CÓ


// ======================= IDENTITY =======================

builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
    options.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<BookStoreWebContext>();
// ↑↑↑ Identity dùng BookStoreWebContext


builder.Services.Configure<IdentityOptions>(options =>
{
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireDigit = false;
});
// ======================= Session support =======================
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(1);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// ======================= MVC =======================
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

var app = builder.Build();

// ======================= TẠO ROLE MẶC ĐỊNH =======================
using (var scope = app.Services.CreateScope())   // tạo scope để lấy service
{
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

    string[] roles = { "Admin", "User" }; // danh sách các role cần tạo

    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            await roleManager.CreateAsync(new IdentityRole(role)); // tạo role nếu chưa tồn tại
        }
    }
}

using (var scope = app.Services.CreateScope())   // tạo scope để lấy service
{
    var service = scope.ServiceProvider;
    var userManager = service.GetRequiredService<UserManager<ApplicationUser>>();
    var roleManager = service.GetRequiredService<RoleManager<IdentityRole>>();

    // Tạo user mặc định
    string adminEmail = "admin@bookstore.com";
    string adminPassword = "Admin@123";

    // Tạo role Admin nếu chưa tồn tại
    if (!await roleManager.RoleExistsAsync("Admin"))
    {
        await roleManager.CreateAsync(new IdentityRole("Admin"));
    }

    // Tạo user Admin nếu chưa tồn tại
    var adminUser = await userManager.FindByEmailAsync(adminEmail);
    if (adminUser == null)
    {
        adminUser = new ApplicationUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            EmailConfirmed = true // Giả sử ApplicationUser có thuộc tính FullName
        };
        var result = await userManager.CreateAsync(adminUser, adminPassword);
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(adminUser, "Admin");
        }
    }
}

// ======================= PIPELINE =======================

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication(); // ← Identity
app.UseAuthorization();

app.UseSession();

app.MapAreaControllerRoute(
    name: "myareas",
    areaName: "Admin",
    pattern: "Admin/{controller=Admin}/{action=Index}/{id?}"
);

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

app.MapRazorPages();
app.Run();