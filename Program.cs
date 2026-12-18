
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.AspNetCore;
using ModelContextProtocol.Server;
using VeterinerKlinigiRandevuTakip.Data;
using VeterinerKlinigiRandevuTakip.Mcp;
using VeterinerKlinigiRandevuTakip.Models;
using VeterinerKlinigiRandevuTakip.Services;

var builder = WebApplication.CreateBuilder(args);

// CORS for MCP Inspector
builder.Services.AddCors(options =>
{
    options.AddPolicy("McpInspector", policy =>
    {
        policy
            .WithOrigins(
                "http://127.0.0.1:6274",
                "http://localhost:6274")
            .AllowAnyMethod()
            .AllowAnyHeader()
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

builder.Services.AddHttpContextAccessor();

// MVC and API Controllers
builder.Services.AddControllersWithViews();

// Groq AI Assistant Service
builder.Services.AddHttpClient<
    IAiAssistantService,
    GroqAiAssistantService>();

// Shared Business Services
builder.Services.AddScoped<
    IVeterinaryClinicService,
    VeterinaryClinicService>();

// MCP Server
var mcpServerBuilder = builder.Services.AddMcpServer()
    .WithHttpTransport()
    .AddAuthorizationFilters();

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

// MCP Authentication
app.Use(async (context, next) =>
{
    if (!context.Request.Path.StartsWithSegments("/mcp"))
    {
        await next();
        return;
    }

    if (HttpMethods.IsOptions(context.Request.Method))
    {
        await next();
        return;
    }

    var configuredEmail = app.Configuration["Mcp:UserEmail"];

    if (!app.Environment.IsDevelopment())
    {
        var expectedToken = app.Configuration["Mcp:ApiKey"];

        var authorizationHeader =
            context.Request.Headers["Authorization"].ToString();

        if (string.IsNullOrWhiteSpace(expectedToken) ||
            !string.Equals(
                authorizationHeader,
                $"Bearer {expectedToken}",
                StringComparison.Ordinal))
        {
            context.Response.StatusCode =
                StatusCodes.Status401Unauthorized;

            await context.Response.WriteAsync(
                "Unauthorized: Missing or invalid MCP API key.");

            return;
        }
    }

    if (string.IsNullOrWhiteSpace(configuredEmail))
    {
        context.Response.StatusCode =
            StatusCodes.Status500InternalServerError;

        await context.Response.WriteAsync(
            "MCP user email is not configured.");

        return;
    }

    var userManager = context.RequestServices
        .GetRequiredService<UserManager<ApplicationUser>>();

    var user = await userManager.FindByEmailAsync(
        configuredEmail);

    if (user == null)
    {
        context.Response.StatusCode =
            StatusCodes.Status500InternalServerError;

        await context.Response.WriteAsync(
            "Configured MCP user was not found.");

        return;
    }

    var claims = new List<Claim>
    {
        new Claim(ClaimTypes.NameIdentifier, user.Id),
        new Claim(
            ClaimTypes.Name,
            user.UserName ?? user.Email ?? user.Id),
        new Claim(
            ClaimTypes.Email,
            user.Email ?? configuredEmail)
    };

    var identity = new ClaimsIdentity(
        claims,
        "McpApiKey");

    context.User = new ClaimsPrincipal(identity);

    await next();
});

app.UseAuthorization();

// MCP Endpoint
var mcpEndpoint = app.MapMcp("/mcp")
    .RequireCors("McpInspector");

if (!app.Environment.IsDevelopment())
{
    mcpEndpoint.RequireAuthorization();
}

// Static Files
app.MapStaticAssets();

// REST API Controllers
app.MapControllers();

// MVC Routes
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Identity Pages
app.MapRazorPages()
    .WithStaticAssets();

app.Run();
