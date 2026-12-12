using ChocolateWarehouse.Data;
using ChocolateWarehouse.Models;
using ChocolateWarehouse.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizePage("/Index");

    options.Conventions.AuthorizeFolder(
        "/Products", "WarehouseOnly");

    options.Conventions.AuthorizeFolder(
        "/Production", "WarehouseOnly");

    options.Conventions.AuthorizeFolder(
        "/Stores", "WarehouseOnly");

    options.Conventions.AuthorizeFolder(
        "/Orders", "WarehouseOnly");

    options.Conventions.AuthorizeFolder(
        "/StockHistory", "WarehouseOnly");

    options.Conventions.AuthorizePage(
        "/Privacy", "WarehouseOnly");

    options.Conventions.AuthorizeFolder(
        "/Store", "StoreOnly");

    options.Conventions.AllowAnonymousToPage("/Login");
    options.Conventions.AllowAnonymousToPage("/AccessDenied");
});

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<StockService>();
builder.Services.AddScoped<StoreService>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<StoreInventoryService>();

builder.Services.AddScoped<
    IPasswordHasher<UserAccount>,
    PasswordHasher<UserAccount>>();

builder.Services.AddAuthentication(
    CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Login";
        options.AccessDeniedPath = "/AccessDenied";

        options.Cookie.Name = "ChocolateWarehouse.Auth";

        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("WarehouseOnly", policy =>
        policy.RequireRole("Warehouse"));

    options.AddPolicy("StoreOnly", policy =>
        policy.RequireRole("Store"));
});

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<ApplicationDbContext>();

    var passwordHasher = scope.ServiceProvider
        .GetRequiredService<IPasswordHasher<UserAccount>>();

    bool warehouseExists = await db.UserAccounts
        .AnyAsync(a => a.Role == AccountRole.Warehouse);

    if (!warehouseExists)
    {
        string username =
            builder.Configuration["InitialWarehouseAccount:Username"]
            ?? "magazyn";

        string password =
            builder.Configuration["InitialWarehouseAccount:Password"]
            ?? "magazyn123";

        var account = new UserAccount
        {
            Username = username.Trim().ToLowerInvariant(),
            Role = AccountRole.Warehouse,
            IsActive = true
        };

        account.PasswordHash =
            passwordHasher.HashPassword(account, password);

        db.UserAccounts.Add(account);

        await db.SaveChangesAsync();
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();

app.UseAuthorization();

app.MapRazorPages();

app.Run();

public partial class Program { }