using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.Sqlite;
using Traeq.Areas.Pharmacy.Services;
using Traeq.Data;
using Traeq.Models;
using Traeq.Repositories;

var builder = WebApplication.CreateBuilder(args);

// Console logging works for local runs without requiring Windows Event Log permissions.
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

builder.Services.AddControllersWithViews();

var sqliteConnection = builder.Configuration.GetConnectionString("SqliteConnection");
if (builder.Environment.IsDevelopment() && !string.IsNullOrWhiteSpace(sqliteConnection))
{
    var connection = new SqliteConnectionStringBuilder(sqliteConnection);
    var databasePath = Path.IsPathRooted(connection.DataSource)
        ? connection.DataSource
        : Path.Combine(builder.Environment.ContentRootPath, connection.DataSource);
    Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);
    connection.DataSource = databasePath;
    sqliteConnection = connection.ToString();
}
builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (builder.Environment.IsDevelopment() && !string.IsNullOrWhiteSpace(sqliteConnection))
        options.UseSqlite(sqliteConnection);
    else
        options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
});

if (builder.Environment.IsDevelopment())
    builder.Services.AddDataProtection().PersistKeysToFileSystem(
        new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, ".local", "keys")));

builder.Services.AddIdentity<User, IdentityRole>(options =>
{
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequiredLength = 6;
    options.Password.RequiredUniqueChars = 0;

    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;

    options.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";
    options.User.RequireUniqueEmail = true;

    options.SignIn.RequireConfirmedEmail = false;
    options.SignIn.RequireConfirmedPhoneNumber = false;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.ExpireTimeSpan = TimeSpan.FromDays(30);
    options.LoginPath = "/User/Login";
    options.AccessDeniedPath = "/User/AccessDenied";
    options.SlidingExpiration = true;
});

builder.Services.AddScoped<IUserRepository<User>, UserRepository>();
builder.Services.AddScoped(typeof(IRepository<>), typeof(GenericRepository<>));
builder.Services.AddScoped<IMedicineService, MedicineService>();

builder.Services.AddHttpClient();

builder.Services.AddSession();

var app = builder.Build();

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

app.UseSession();

app.MapControllerRoute(
    name: "admin",
    pattern: "Admin/{controller=Home}/{action=Index}/{id?}",
    defaults: new { area = "Admin" });

app.MapControllerRoute(
    name: "pharmacy",
    pattern: "Pharmacy/{controller=Dashboard}/{action=Index}/{id?}",
    defaults: new { area = "Pharmacy" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<AppDbContext>();
        await context.Database.EnsureCreatedAsync();

        var userManager = services.GetRequiredService<UserManager<User>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        await SeedData.Initialize(services, userManager, roleManager);
        if (app.Environment.IsDevelopment())
            await DemoDataSeeder.InitializeAsync(context, userManager);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred seeding the DB.");
        if (app.Environment.IsDevelopment())
        {
            throw;
        }
    }
}

app.Run();

public static class SeedData
{
    public static async Task Initialize(IServiceProvider serviceProvider,
        UserManager<User> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        string[] roles = { "Admin", "Pharmacy", "User" };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        var adminEmail = "admin@traeq.com";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);

        if (adminUser == null)
        {
            var newAdmin = new User
            {
                FullName = "System Admin",
                UserName = "admin",
                Email = adminEmail,
                EmailConfirmed = true,
                PhoneNumberConfirmed = true,
                AccountType = "Admin",
                IsActive = true,
                IsDelete = false,
                CreateDate = DateTime.Now
            };

            var result = await userManager.CreateAsync(newAdmin, "Admin@123");

            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(newAdmin, "Admin");
            }
            else
            {
                foreach (var error in result.Errors)
                {
                    Console.WriteLine($"Error creating admin: {error.Description}");
                }
            }
        }
    }
}
public partial class Program { }
