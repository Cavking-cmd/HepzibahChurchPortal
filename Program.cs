using ChurchPortal.AuthService;
using ChurchPortal.DataContext;
using ChurchPortal.Repositories.Implementattions;
using ChurchPortal.Repositories.Interfaces;
using ChurchPortal.Services.Implementations;
using ChurchPortal.Services.Interfaces;
using Fido2NetLib;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

// ASP.NET Core never reads .env files on its own, so the Resend key that lives
// in .env was invisible to the app when it ran locally. Load it here, before
// the builder reads configuration. Variables that are already set (for
// example in the Render dashboard) always win over the file.
DotEnv.Load(Path.Combine(Directory.GetCurrentDirectory(), ".env"));

var builder = WebApplication.CreateBuilder(args);

// Who receives the monthly attendance report, and when. Edit MonthlyReports.json
// (next to this file) to change the list. Environment variables still override it.
builder.Configuration.AddJsonFile("MonthlyReports.json", optional: true, reloadOnChange: true);
builder.Configuration.AddEnvironmentVariables();

builder.Services.AddControllers()
 .AddJsonOptions(options =>
  {
      options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
  });
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader()
              // Lets the browser read the file name of PDF and Excel downloads.
              .WithExposedHeaders("Content-Disposition");
    });
});

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "ChurchPortal API", Version = "v1" });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: 'Bearer {token}'",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" },
                Scheme = "oauth2",
                Name = "Bearer",
                In = ParameterLocation.Header
            },
            new List<string>()
        }
    });
});

builder.Services.AddDbContext<ChurchPortalDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")!));

var jwt = builder.Configuration.GetSection("Jwt");
builder.Services.AddAuthentication("Bearer")
    .AddJwtBearer("Bearer", options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt["Issuer"],
            ValidAudience = jwt["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!))
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddMemoryCache();
builder.Services.AddFido2(options =>
{
    options.ServerDomain = "localhost";
    options.ServerName = "ChurchPortal";
    options.Origins = new HashSet<string> { "http://localhost:5173" };
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IPasskeyService, PasskeyService>();
builder.Services.AddScoped<IAuthService, ChurchPortal.AuthService.AuthService>();
builder.Services.AddScoped<IServiceService, ServiceService>();
builder.Services.AddScoped<IAttendanceService, AttendanceService>();
builder.Services.AddScoped<IFellowshipCenterService, FellowshipCenterService>();
builder.Services.AddScoped<IFellowshipAttendanceService, FellowshipAttendanceService>();
builder.Services.AddScoped<IFellowshipManagementService, FellowshipManagementService>();
builder.Services.AddScoped<IInventoryItemService, InventoryItemService>();
builder.Services.AddScoped<IInventorySerialService, InventorySerialService>();
builder.Services.AddScoped<IAttendanceReportService, AttendanceReportService>();
builder.Services.AddScoped<IFellowshipReportService, FellowshipReportService>();
builder.Services.AddScoped<IInventoryReportService, InventoryReportService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IReimbursementService, ReimbursementService>();
builder.Services.AddScoped<IBudgetService, BudgetService>();
builder.Services.AddScoped<IDepartmentService, DepartmentService>();
builder.Services.AddScoped<IInventoryCategoryService, InventoryCategoryService>();
builder.Services.AddScoped<IPastorService, PastorService>();
builder.Services.AddScoped<IFinancialReportService, FinancialReportService>();
builder.Services.Configure<BudgetOptions>(builder.Configuration.GetSection("Budget"));
builder.Services.Configure<ReimbursementOptions>(builder.Configuration.GetSection("Reimbursements"));
builder.Services.Configure<MonthlyReportOptions>(builder.Configuration.GetSection("MonthlyReports"));
builder.Services.AddScoped<IMonthlyAttendanceReportService, MonthlyAttendanceReportService>();
builder.Services.AddHostedService<MonthlyReportWorker>();

// Public sign-up is the only anonymous write endpoint; slow down scripted abuse.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("signup", limiter =>
    {
        limiter.PermitLimit = 20;
        limiter.Window = TimeSpan.FromMinutes(10);
        limiter.QueueLimit = 0;
        limiter.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
    });
});

builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection("Email"));
builder.Services.PostConfigure<EmailOptions>(options =>
{
    // Accept the common flat environment variable names so a single
    // RESEND_API_KEY is enough to turn email on in production.
    if (string.IsNullOrWhiteSpace(options.ResendApiKey))
    {
        options.ResendApiKey = builder.Configuration["RESEND_API_KEY"]
            ?? builder.Configuration["Resend:ApiKey"];
    }

    if (string.IsNullOrWhiteSpace(options.From))
    {
        options.From = EmailOptions.DefaultFrom;
    }

    if (string.IsNullOrWhiteSpace(options.ResendFromName))
    {
        options.ResendFromName = EmailOptions.DefaultFromName;
    }

    if (string.IsNullOrWhiteSpace(options.FrontendBaseUrl))
    {
        options.FrontendBaseUrl = EmailOptions.DefaultFrontendBaseUrl;
    }
});
builder.Services.AddHttpClient<IEmailSender, ResendEmailSender>();

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IRoleRepository, RoleRepository>();
builder.Services.AddScoped<IUserRoleRepository, UserRoleRepository>();
builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();
builder.Services.AddScoped<IServiceRepository, ServiceRepository>();
builder.Services.AddScoped<IAttendanceRepository, AttendanceRepository>();
builder.Services.AddScoped<IFellowshipCenterRepository, FellowshipCenterRepository>();
builder.Services.AddScoped<IFellowshipAttendanceRepository, FellowshipAttendanceRepository>();
builder.Services.AddScoped<IInventoryItemRepository, InventoryItemRepository>();
builder.Services.AddScoped<IUserCredentialRepository, UserCredentialRepository>();
builder.Services.AddScoped<IReimbursementRepository, ReimbursementRepository>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<IDepartmentRepository, DepartmentRepository>();
builder.Services.AddScoped<IInventoryCategoryRepository, InventoryCategoryRepository>();
builder.Services.AddScoped<IPastorRepository, PastorRepository>();

builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

var app = builder.Build();

using (var startupScope = app.Services.CreateScope())
{
    var emailSender = startupScope.ServiceProvider.GetRequiredService<IEmailSender>();
    var emailOptions = startupScope.ServiceProvider.GetRequiredService<IOptions<EmailOptions>>().Value;
    app.Logger.LogInformation(
        "Email delivery configured: {Configured} (from: {From})",
        emailSender.IsConfigured,
        emailOptions.From);
}
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider
        .GetRequiredService<ChurchPortalDbContext>();

    await InventorySeeder.SeedAsync(context);
    await InventoryCategorySeeder.RunAsync(context, app.Logger);
    await InventoryTagger.EnsureAsync(context, app.Logger);
    await UserSeeder.SeedAsync(context);
    await FellowshipCenterSeeder.SeedAsync(context, app.Logger);
    await ReimbursementLegacyFixer.RunAsync(context, app.Logger);
}

if (!app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseCors("AllowAll");

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();

app.Run();
