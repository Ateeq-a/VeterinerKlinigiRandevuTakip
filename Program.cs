
using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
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

// Groq AI Assistant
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

// Automatically prepare clinic data in Development.
// Existing data is preserved.
// Running this multiple times will not create duplicates.
if (app.Environment.IsDevelopment())
{
    await ClinicDataSeeder.SeedAsync(app.Services);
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

    var userIdHeader =
        context.Request.Headers["X-VetCare-UserId"].ToString();

    var timestampHeader =
        context.Request.Headers["X-VetCare-Timestamp"].ToString();

    var signatureHeader =
        context.Request.Headers["X-VetCare-Signature"].ToString();

    bool hasInternalHeaders =
        !string.IsNullOrWhiteSpace(userIdHeader) ||
        !string.IsNullOrWhiteSpace(timestampHeader) ||
        !string.IsNullOrWhiteSpace(signatureHeader);

    var userManager = context.RequestServices
        .GetRequiredService<UserManager<ApplicationUser>>();

    // Internal AI-to-MCP authentication
    if (hasInternalHeaders)
    {
        var secret = app.Configuration["Mcp:ApiKey"];

        bool validSignature = false;

        if (!string.IsNullOrWhiteSpace(secret) &&
            !string.IsNullOrWhiteSpace(userIdHeader) &&
            !string.IsNullOrWhiteSpace(signatureHeader) &&
            long.TryParse(
                timestampHeader,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var timestamp))
        {
            var currentTime = DateTimeOffset.UtcNow
                .ToUnixTimeSeconds();

            if (timestamp >= currentTime - 300 &&
                timestamp <= currentTime + 300)
            {
                var payload =
                    $"{userIdHeader}.{timestampHeader}";

                using var hmac = new HMACSHA256(
                    Encoding.UTF8.GetBytes(secret));

                var expectedSignature = hmac.ComputeHash(
                    Encoding.UTF8.GetBytes(payload));

                try
                {
                    var suppliedSignature =
                        Convert.FromHexString(signatureHeader);

                    validSignature =
                        CryptographicOperations.FixedTimeEquals(
                            expectedSignature,
                            suppliedSignature);
                }
                catch (FormatException)
                {
                    validSignature = false;
                }
            }
        }

        if (!validSignature)
        {
            context.Response.StatusCode =
                StatusCodes.Status401Unauthorized;

            await context.Response.WriteAsync(
                "Invalid MCP internal authentication.");

            return;
        }

        var internalUser = await userManager.FindByIdAsync(
            userIdHeader);

        if (internalUser == null)
        {
            context.Response.StatusCode =
                StatusCodes.Status401Unauthorized;

            await context.Response.WriteAsync(
                "MCP user was not found.");

            return;
        }

        var internalClaims = new List<Claim>
        {
            new Claim(
                ClaimTypes.NameIdentifier,
                internalUser.Id),

            new Claim(
                ClaimTypes.Name,
                internalUser.UserName ??
                internalUser.Email ??
                internalUser.Id),

            new Claim(
                ClaimTypes.Email,
                internalUser.Email ?? string.Empty)
        };

        var internalRoles =
            await userManager.GetRolesAsync(internalUser);

        foreach (var role in internalRoles)
        {
            internalClaims.Add(
                new Claim(ClaimTypes.Role, role));
        }

        context.User = new ClaimsPrincipal(
            new ClaimsIdentity(
                internalClaims,
                "McpInternal"));

        await next();
        return;
    }

    // External MCP authentication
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

    // MCP Inspector identity
    var configuredEmail = app.Configuration["Mcp:UserEmail"];

    if (string.IsNullOrWhiteSpace(configuredEmail))
    {
        context.Response.StatusCode =
            StatusCodes.Status500InternalServerError;

        await context.Response.WriteAsync(
            "MCP user email is not configured.");

        return;
    }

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
        new Claim(
            ClaimTypes.NameIdentifier,
            user.Id),

        new Claim(
            ClaimTypes.Name,
            user.UserName ?? user.Email ?? user.Id),

        new Claim(
            ClaimTypes.Email,
            user.Email ?? configuredEmail)
    };

    var rolesForInspector =
        await userManager.GetRolesAsync(user);

    foreach (var role in rolesForInspector)
    {
        claims.Add(
            new Claim(ClaimTypes.Role, role));
    }

    context.User = new ClaimsPrincipal(
        new ClaimsIdentity(
            claims,
            "McpApiKey"));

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
