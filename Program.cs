
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WMS_Warehouse_Management_System.EF;
using WMS_Warehouse_Management_System.Model;
using WMS_Warehouse_Management_System.Security;

var builder = WebApplication.CreateBuilder(args);

// 1. Add MVC controllers and views
builder.Services.AddControllersWithViews();

// 2. Configure SQL Server Database
var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Database connection string not found.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

// 3. Add Data Protection
builder.Services.AddDataProtection();

// 4. Configure ASP.NET Core Identity
builder.Services
    .AddIdentity<ApplicationUser, ApplicationRole>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = true;

        options.User.RequireUniqueEmail = true;

        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan =
            TimeSpan.FromMinutes(15);
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/account/login";
    options.AccessDeniedPath = "/account/access-denied";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.SlidingExpiration = true;
});

// 5. Add Authorization
builder.Services.AddAuthorization();

// 6. Configure OpenAPI
builder.Services.AddOpenApi();

var app = builder.Build();

// Apply the initial database schema automatically when SQL Server is available.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    try
    {
        await db.Database.MigrateAsync();
    }
    catch (Exception exception)
    {
        try
        {
            // Adopt a database that already contains the WMS tables but has no migration history.
            await db.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[dbo].[Categories]', N'U') IS NOT NULL
   AND OBJECT_ID(N'[dbo].[__EFMigrationsHistory]', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM [dbo].[__EFMigrationsHistory]
        WHERE [MigrationId] = N'20261221094524_InitialCreate')
    BEGIN
        INSERT INTO [dbo].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
        VALUES (N'20261221094524_InitialCreate', N'10.0.16');
    END
END");
        }
        catch (Exception adoptionException)
        {
            app.Logger.LogError(adoptionException,
                "Database migration failed and the existing-schema fallback could not be applied.");
        }

        app.Logger.LogError(exception,
            "Database migration failed. Verify the DefaultConnection setting and SQL Server availability.");
    }

    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
    foreach (var roleName in WmsRoles.All)
    {
        if (!await roleManager.RoleExistsAsync(roleName))
        {
            var roleResult = await roleManager.CreateAsync(new ApplicationRole
            {
                Name = roleName,
                Description = $"Warehouse {roleName} role"
            });
            if (!roleResult.Succeeded)
                throw new InvalidOperationException($"Could not create role '{roleName}': {string.Join(", ", roleResult.Errors.Select(error => error.Description))}");
        }
    }

    var adminEmail = builder.Configuration["Warehouse:BootstrapAdmin:Email"];
    var adminPassword = builder.Configuration["Warehouse:BootstrapAdmin:Password"];
    Stop-Process -Id 20636if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
    {
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                FullName = builder.Configuration["Warehouse:BootstrapAdmin:FullName"] ?? "System Administrator",
                EmployeeCode = builder.Configuration["Warehouse:BootstrapAdmin:EmployeeCode"] ?? "ADMIN-001",
                IsActive = true,
                MustChangePassword = !builder.Environment.IsDevelopment()
            };
            var createResult = await userManager.CreateAsync(admin, adminPassword);
            if (!createResult.Succeeded)
                throw new InvalidOperationException($"Could not create bootstrap admin: {string.Join(", ", createResult.Errors.Select(error => error.Description))}");
        }

        if (!await userManager.IsInRoleAsync(admin, WmsRoles.Admin))
        {
            var addRoleResult = await userManager.AddToRoleAsync(admin, WmsRoles.Admin);
            if (!addRoleResult.Succeeded)
                throw new InvalidOperationException($"Could not assign the bootstrap admin role: {string.Join(", ", addRoleResult.Errors.Select(error => error.Description))}");
        }
    }
    else
    {
        app.Logger.LogWarning("No bootstrap administrator configured. Set Warehouse:BootstrapAdmin:Email and Warehouse:BootstrapAdmin:Password to create the first admin account.");
    }
}

app.MapGet("/db-test", async (AppDbContext db) =>
{
    bool connected = await db.Database.CanConnectAsync();
    return Results.Ok(new
    {
        Database = "WarehouseManagementDB",
        Connected = connected
    });
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseStaticFiles();
app.UseAuthentication();
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true)
    {
        var path = context.Request.Path;
        if (path.StartsWithSegments("/account/change-password") || path.StartsWithSegments("/account/logout"))
        {
            await next();
            return;
        }

        var userManager = context.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
        var signedInUser = await userManager.GetUserAsync(context.User);
        if (signedInUser is null || !signedInUser.IsActive)
        {
            await context.SignOutAsync(IdentityConstants.ApplicationScheme);
            context.Response.Redirect("/account/login");
            return;
        }

        if (signedInUser.MustChangePassword)
        {
            if (path.StartsWithSegments("/api"))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsync("Change your password before using the system.");
                return;
            }

            context.Response.Redirect("/account/change-password");
            return;
        }
    }

    await next();
});
app.UseAuthorization();

app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
