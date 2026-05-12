using BobsBookstoreClassic.Data;
using Bookstore.Data;
using Bookstore.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NLog;
using NLog.Web;

var logger = LogManager.Setup().LoadConfigurationFromAppSettings().GetCurrentClassLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Initialize BookstoreConfiguration from appsettings.json / environment variables
    BookstoreConfiguration.Initialize(builder.Configuration);

    // Load additional settings from AWS SSM if configured
    ConfigurationSetup.ConfigureConfiguration();

    // Configure NLog
    LoggingSetup.ConfigureLogging();
    builder.Logging.ClearProviders();
    builder.Host.UseNLog();

    // Add MVC with views
    builder.Services.AddControllersWithViews(options =>
    {
        options.Filters.Add(new Microsoft.AspNetCore.Mvc.Authorization.AuthorizeFilter());
    });

    // Add EF Core DbContext
    var connectionString = BookstoreConfiguration.GetConnectionString("BookstoreDatabaseConnection");
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlServer(connectionString));

    // Add authentication
    builder.Services.AddBookstoreAuthentication();

    // Add application services
    builder.Services.AddBookstoreServices(builder.Environment);

    // Add HttpContextAccessor
    builder.Services.AddHttpContextAccessor();

    var app = builder.Build();

    // Ensure database is created and seeded
    using (var scope = app.Services.CreateScope())
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.Database.EnsureCreated();
        BookstoreDbSeeder.Seed(dbContext);
    }

    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Admin/Error/Support");
        app.UseHsts();
    }

    app.UseHttpsRedirection();
    app.UseStaticFiles();

    app.UseRouting();

    // Local authentication middleware (must be before UseAuthentication)
    app.UseBookstoreAuthentication();

    app.UseAuthentication();
    app.UseAuthorization();

    // Area route
    app.MapControllerRoute(
        name: "areas",
        pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

    // Default route
    app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}");

    app.Run();
}
catch (Exception ex)
{
    logger.Error(ex, "Application startup failed");
    throw;
}
finally
{
    LogManager.Shutdown();
}
