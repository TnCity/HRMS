using System.Globalization;
using System.Text;
using HRMS.BLL.AI;
using HRMS.BLL.MCP;
using HRMS.BLL.Services;
using HRMS.DAL;
using HRMS.DAL.Repositories;
using HRMS.Entities;
using HRMS.web.MCP;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Rotativa.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// DB
builder.Services.AddDbContext<HRMSDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// Localization
builder.Services.AddLocalization(options =>
{
    options.ResourcesPath = "Resources";
});

// MVC
builder.Services.AddControllersWithViews()
    .AddViewLocalization()
    .AddDataAnnotationsLocalization();

// Repositories
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();

builder.Services.AddScoped<IJobRepository, JobRepository>();

// Services
builder.Services.AddScoped<EmployeeService>();

builder.Services.AddScoped<AttendanceService>();

builder.Services.AddScoped<PerformanceService>();

builder.Services.AddScoped<JobService>();

builder.Services.AddScoped<EmailService>();

builder.Services.AddScoped<QRCodeService>();

builder.Services.AddScoped<IMeetingRoomRepository, MeetingRoomRepository>();

builder.Services.AddScoped<IMeetingRoomService, MeetingRoomService>();
builder.Services.Configure<ZoomSettings>(
    builder.Configuration.GetSection("ZoomSettings"));

builder.Services.AddHttpClient<IZoomService, ZoomService>();

builder.Services.Configure<NvidiaAISettings>(
    builder.Configuration.GetSection("NvidiaAISettings"));

builder.Services.AddHttpClient<INvidiaAIService, NvidiaAIService>(client =>
{
    client.Timeout = TimeSpan.FromMinutes(3);
});

builder.Services.AddHttpContextAccessor();
builder.Services.Configure<McpSettings>(
    builder.Configuration.GetSection("McpSettings"));
builder.Services.AddScoped<IMcpExecutionContext, HttpMcpExecutionContext>();
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly(typeof(HrmsReadTools).Assembly)
    .WithResourcesFromAssembly(typeof(HrmsResources).Assembly);

builder.Services.AddScoped<IReadOnlyQueryRepository, ReadOnlyQueryRepository>();
builder.Services.AddScoped<IHRMSDbAssistantService, HRMSDbAssistantService>();

builder.Services.AddScoped<PasswordResetRepository>();
builder.Services.AddScoped<PasswordResetService>();


// Session
builder.Services.AddDistributedMemoryCache();

builder.Services.AddSession();

// JWT
builder.Services.AddAuthentication("JwtAuth")
    .AddJwtBearer("JwtAuth", options =>
    {
        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = false,
                ValidateAudience = false,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,

                IssuerSigningKey =
                    new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(
                            "THIS_IS_MY_SECRET_KEY_12345"))
            };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// Localization cultures
var cultures = new[]
{
    new CultureInfo("en"),
    new CultureInfo("bn")
};

app.UseRequestLocalization(
    new RequestLocalizationOptions
    {
        DefaultRequestCulture =
            new RequestCulture("en"),

        SupportedCultures = cultures,

        SupportedUICultures = cultures
    });

// Rotativa
RotativaConfiguration.Setup(
    app.Environment.WebRootPath,
    "Rotativa");

// Middleware
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");

    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

app.UseSession();

app.UseAuthentication();

app.UseAuthorization();

var mcpSettings = app.Services.GetRequiredService<IOptions<McpSettings>>().Value;
if (mcpSettings.EnableHttpEndpoint)
{
    var mcpPath = string.IsNullOrWhiteSpace(mcpSettings.EndpointPath)
        ? "/mcp"
        : mcpSettings.EndpointPath;

    app.UseWhen(
        context => context.Request.Path.StartsWithSegments(mcpPath, StringComparison.OrdinalIgnoreCase),
        branch =>
        {
            branch.Use(async (context, next) =>
            {
                if (mcpSettings.RequireAuth)
                {
                    var execContext = context.RequestServices.GetRequiredService<IMcpExecutionContext>();
                    if (!execContext.IsAuthenticated)
                    {
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        await context.Response.WriteAsJsonAsync(new { error = "Unauthorized MCP access." });
                        return;
                    }
                }

                await next();
            });
        });

    app.MapMcp(mcpPath);
}

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();