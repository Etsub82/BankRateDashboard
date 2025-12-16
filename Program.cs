using BankRateDashboard.Data;
using BankRateDashboard.Service;
using BankRateDashboard.Service;
using BankRateDashboard.Service;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// Database
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

// Register all scraper services
builder.Services.AddScoped<IScraperService, CbeScraper>();
builder.Services.AddScoped<IScraperService, AwashScraper>();
builder.Services.AddScoped<IScraperService, DashenScraper>();
builder.Services.AddScoped<IScraperService, AbyssiniaScraper>();

// Register ScraperManager
builder.Services.AddScoped<ScraperManager>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();
app.UseRouting();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// ✅ Run all scrapers at startup
using (var scope = app.Services.CreateScope())
{
    var manager = scope.ServiceProvider.GetRequiredService<ScraperManager>();
    await manager.RunAllScrapersAsync();
}

app.Run();
