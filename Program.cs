
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.AspNetCore;
using ModelContextProtocol.Server;
using VeterinerKlinigiRandevuTakip.Data;
using VeterinerKlinigiRandevuTakip.Mcp;
using VeterinerKlinigiRandevuTakip.Models;
using VeterinerKlinigiRandevuTakip.Services;

var builder = WebApplication.CreateBuilder(args);

// CORS for MCP Browser Client
builder.Services.AddCors(options =>
{
    options.AddPolicy("McpBrowserClient", policy =>
    {
        policy
            .WithOrigins(
                "http://127.0.0.1:6274",
                "http://localhost:6274")
            .WithMethods("POST", "GET", "DELETE")
            .WithHeaders(
                "Content-Type",
                "Authorization",
                "MCP-Protocol-Version",
                "Mcp-Session-Id",
                "Last-Event-ID")
            .WithExposedHeaders("Mcp-Session-Id");
    });

    options.AddPolicy("McpInspector", policy =>
    {
        policy.WithOrigins("http://127.0.0.1:6274")
            .WithMethods("GET", "POST", "DELETE")
            .WithHeaders(
                "Content-Type",
                "Authorization",
                "MCP-Protocol-Version",
                "Mcp-Session-Id")
            .WithExposedHeaders("Mcp-Session-Id");
    });
});

// Database Connection
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Identity and Roles
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
    options.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.AddAuthorization();

// HTTP Context Accessor
builder.Services.AddHttpContextAccessor();

// MVC
builder.Services.AddControllersWithViews();

// Shared Business Services
builder.Services.AddScoped<
    IVeterinaryClinicService,
    VeterinaryClinicService>();

// MCP Server
var mcpServerBuilder = builder.Services.AddMcpServer()
    .WithHttpTransport()
    .AddAuthorizationFilters();

// Register MCP Tools
mcpServerBuilder.WithTools<VeterinaryClinicMcpTools>();

var app = builder.Build();

// Ensure required roles exist
using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider
        .GetRequiredService<RoleManager<IdentityRole>>();

    string[] roles =
    {
        "Admin",
        "Veterinarian",
        "Member"
    };

    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            var result = await roleManager.CreateAsync(
                new IdentityRole(role));

            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to create role: {role}");
            }
        }
    }
}

// HTTP Pipeline
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseRouting();

app.UseCors();

app.UseAuthentication();
app.UseAuthorization();

// MCP Endpoint
var mcpEndpoint = app.MapMcp("/mcp")
    .RequireCors("McpInspector");

// Require authentication outside Development
if (!app.Environment.IsDevelopment())
{
    mcpEndpoint.RequireAuthorization();
}

// Static Files
app.MapStaticAssets();

// MVC Routes
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Identity Pages
app.MapRazorPages()
    .WithStaticAssets();

app.Run();
