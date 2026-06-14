using BashOrg.Web.Data;
using BashOrg.Web.Data.Seed;
using BashOrg.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

if (!builder.Environment.IsDevelopment())
{
    RequireConfiguration(builder.Configuration, "ConnectionStrings:Default");
    var adminPassword = RequireConfiguration(builder.Configuration, "Admin:Password");
    if (adminPassword.Length < 16)
    {
        throw new InvalidOperationException("Production Admin:Password must be set to a non-default value with at least 16 characters.");
    }

    var allowedHosts = RequireConfiguration(builder.Configuration, "AllowedHosts");
    if (allowedHosts.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Contains("*"))
    {
        throw new InvalidOperationException("Production AllowedHosts must list explicit host names.");
    }
}

var dataProtectionKeys = builder.Configuration["DataProtection:KeysPath"];
if (!string.IsNullOrWhiteSpace(dataProtectionKeys))
{
    var keyPath = Path.IsPathRooted(dataProtectionKeys)
        ? dataProtectionKeys
        : Path.Combine(builder.Environment.ContentRootPath, dataProtectionKeys);
    Directory.CreateDirectory(keyPath);

    builder.Services.AddDataProtection()
        .PersistKeysToFileSystem(new DirectoryInfo(keyPath))
        .SetApplicationName("BashOrg.Web");
}
else
{
    builder.Services.AddDataProtection()
        .SetApplicationName("BashOrg.Web");
}

builder.Services.AddRazorPages();
builder.Services.AddDbContext<BashOrgDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddScoped<QuoteService>();
builder.Services.AddScoped<QuoteSeedImporter>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Admin";
        options.AccessDeniedPath = "/Admin";
    });
builder.Services.AddAuthorization();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

if (app.Configuration.GetValue("Database:AutoMigrate", true))
{
    await app.MigrateAndSeedAsync();
}

app.Run();

static string RequireConfiguration(IConfiguration configuration, string key)
{
    var value = configuration[key];
    if (string.IsNullOrWhiteSpace(value))
    {
        throw new InvalidOperationException($"{key} must be configured.");
    }

    return value;
}
