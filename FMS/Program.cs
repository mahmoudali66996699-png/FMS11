using FMS.BusinessLogic.Services;
using FMS.BusinessLogic.Services.Archives;
using FMS.BusinessLogic.Services.Staff;
using FMS.BusinessLogic.Services.Auth;
using FMS.BusinessLogic.Services.Category;
using FMS.BusinessLogic.Services.Dashboard;
using FMS.BusinessLogic.Services.Email;
using FMS.BusinessLogic.Services.Notifications;
using FMS.BusinessLogic.Services.PasswordReset;
using FMS.BusinessLogic.Services.Phases;
using FMS.BusinessLogic.Services.PhaseTransition;
using FMS.BusinessLogic.Services.Profiles;
using FMS.BusinessLogic.Services.Rooms;
using FMS.BusinessLogic.Services.Scan;
using FMS.BusinessLogic.Services.Viewer;
using FMS.Common;
using Microsoft.AspNetCore.Authorization;
using FMS.BusinessLogic.Services.FloorPlans;
using FMS.BusinessLogic.Services.StaffCleanup;
using FMS.BusinessLogic.Services.Tasks;
using FMS.BusinessLogic.Services.Users;
using FMS.DataAccess.Data;
using FMS.DataAccess.Repositories.Archives;
using FMS.DataAccess.Repositories.Staff;
using FMS.DataAccess.Repositories.Category;
using FMS.DataAccess.Repositories.Dashboard;
using FMS.DataAccess.Repositories.EmailOutbox;
using FMS.DataAccess.Repositories.EmailVerificationTokens;
using FMS.DataAccess.Repositories.Notifications;
using FMS.DataAccess.Repositories.PasswordResetTokens;
using FMS.DataAccess.Repositories.Phases;
using FMS.DataAccess.Repositories.PhaseTransition;
using FMS.DataAccess.Repositories.Profiles;
using FMS.DataAccess.Repositories.Rooms;
using FMS.DataAccess.Repositories.FloorPlans;
using FMS.DataAccess.Repositories.StaffCleanup;
using FMS.DataAccess.Repositories.Tasks;
using FMS.DataAccess.Repositories.Users;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHostedService<FMS.PhaseTransitionWorker>();
builder.Services.AddHostedService<FMS.StaffMonthlyCleanupWorker>();
builder.Services.AddHostedService<FMS.NotificationWorker>();
builder.Services.AddHostedService<FMS.NotificationCleanupWorker>();
builder.Services.AddHostedService<FMS.EmailOutboxWorker>();

builder.Services.AddDbContext<FmsContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Factory جنب الـ AddDbContext العادي — لازم لأنو DashboardRepository بيشغل الاستعلامات بالتوازي (Task.WhenAll)
builder.Services.AddDbContextFactory<FmsContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")),
    ServiceLifetime.Scoped);

builder.Services.AddSingleton(TimeProvider.System);

// Repositories
builder.Services.AddScoped<IArchiveRepository, ArchiveRepository>();
builder.Services.AddScoped<IStaffRepository, StaffRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();
builder.Services.AddScoped<IEmailOutboxRepository, EmailOutboxRepository>();
builder.Services.AddScoped<IEmailVerificationTokenRepository, EmailVerificationTokenRepository>();
builder.Services.AddScoped<IDashboardRepository, DashboardRepository>();
builder.Services.AddScoped<IRoomRepository, RoomRepository>();
builder.Services.AddScoped<IFloorPlanRepository, FloorPlanRepository>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<ITaskRepository, TaskRepository>();
builder.Services.AddScoped<IPhaseRepository, PhaseRepository>();
builder.Services.AddScoped<IProfileRepository, ProfileRepository>();
builder.Services.AddScoped<IPhaseTransitionRepository, PhaseTransitionRepository>();
builder.Services.AddScoped<IStaffCleanupRepository, StaffCleanupRepository>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();

// Services
builder.Services.AddScoped<IArchiveService, ArchiveService>();
builder.Services.AddScoped<IStaffService, StaffService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IPasswordResetTokenGenerator, PasswordResetTokenGenerator>();

// Email:UseSmtp (not the environment) decides this, so a developer can opt into
// sending through a real mailbox locally without it silently flipping back off
// outside Development. Its settings are validated at startup, not on first send.
if (builder.Configuration.GetValue<bool>("Email:UseSmtp"))
{
    builder.Services.AddOptions<SmtpOptions>()
        .Bind(builder.Configuration.GetSection("Smtp"))
        .ValidateDataAnnotations()
        .ValidateOnStart();
    builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
}
else
{
    builder.Services.AddScoped<IEmailSender, LoggingEmailSender>();
}

builder.Services.AddScoped<IEmailOutboxDispatchService, EmailOutboxDispatchService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IRoomService, RoomService>();
builder.Services.AddScoped<IFloorPlanService, FloorPlanService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<ITaskService, TaskService>();
builder.Services.AddScoped<IPhaseService, PhaseService>();
builder.Services.AddScoped<IProfileService, ProfileService>();
builder.Services.AddScoped<IPhaseTransitionService, PhaseTransitionService>();
builder.Services.AddScoped<IStaffCleanupService, StaffCleanupService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IScanService, ScanService>();
builder.Services.AddScoped<IViewerService, ViewerService>();

// CORS - allowed frontend origins come from configuration (Cors:AllowedOrigins), localhost by default for development.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
if (allowedOrigins is not { Length: > 0 })
    allowedOrigins = new[] { "http://localhost:5173", "http://localhost:5174" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod());
});

// Brute-force protection for the anonymous auth endpoints (login / register), per client IP.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    // Anonymous QR scan endpoints: a little more room than login, still enough to stop token guessing.
    options.AddPolicy("scan", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

// JWT Authentication
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
    throw new InvalidOperationException(
        "Jwt:Key is missing or too short (min 32 bytes). Set it with user-secrets or an environment variable.");
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    };

    // A signed token alone is not enough: the account must still be active/approved with the same role,
    // so deactivating or demoting a user takes effect immediately instead of when the token expires.
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var idClaim = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var roleClaim = context.Principal?.FindFirstValue(ClaimTypes.Role);

            // A viewer is not an account: its token is valid only while the scanned room still exists.
            if (roleClaim == AppRoles.Viewer)
            {
                var viewerDb = context.HttpContext.RequestServices.GetRequiredService<FmsContext>();
                var roomClaim = context.Principal?.FindFirstValue(AppRoles.RoomIdClaim);
                var roomExists = int.TryParse(roomClaim, out var viewerRoomId)
                    && await viewerDb.Rooms.AsNoTracking().AnyAsync(r => r.Id == viewerRoomId, context.HttpContext.RequestAborted);

                if (!roomExists)
                    context.Fail("The scanned room no longer exists.");
                return;
            }

            if (!int.TryParse(idClaim, out var userId))
            {
                context.Fail("Invalid token subject.");
                return;
            }

            var db = context.HttpContext.RequestServices.GetRequiredService<FmsContext>();
            var account = await db.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new { u.IsActive, u.IsApproved, u.Role, u.SecurityStamp })
                .FirstOrDefaultAsync(context.HttpContext.RequestAborted);

            var stampClaim = context.Principal?.FindFirstValue(AppRoles.SecurityStampClaim);
            var tokenStampIsCurrent = Guid.TryParse(stampClaim, out var tokenStamp)
                && account is not null && tokenStamp == account.SecurityStamp;

            if (account is null || !account.IsActive || !account.IsApproved || account.Role != roleClaim || !tokenStampIsCurrent)
                context.Fail("The account is no longer allowed to sign in.");
        }
    };
});

builder.Services.AddAuthorization(options =>
{
    // A bare [Authorize] means "a staff account": viewers (QR guests) must never reach those endpoints.
    options.DefaultPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .RequireRole(AppRoles.Admin, AppRoles.User)
        .Build();

    options.AddPolicy("ViewerOnly", policy => policy
        .RequireAuthenticatedUser()
        .RequireRole(AppRoles.Viewer));
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();

var app = builder.Build();

// Catches anything that escapes the Result<T> pattern used across the Services,
// logs it server-side, and returns a uniform ProblemDetails response without
// leaking internal exception details to the client.
app.UseExceptionHandler(exceptionHandlerApp =>
{
    exceptionHandlerApp.Run(async context =>
    {
        var exceptionFeature = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>();
        if (exceptionFeature?.Error is { } ex)
        {
            var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
            logger.LogError(ex, "Unhandled exception while processing {Method} {Path}.", context.Request.Method, context.Request.Path);
        }

        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsJsonAsync(new Microsoft.AspNetCore.Mvc.ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "An unexpected error occurred.",
            Type = "https://tools.ietf.org/html/rfc9110#section-15.6.1"
        });
    });
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";
    headers["X-Frame-Options"] = "DENY";
    headers["Referrer-Policy"] = "no-referrer";
    await next();
});

// CORS must come before UseAuthentication and UseAuthorization
app.UseCors("AllowFrontend");
app.UseRateLimiter();

// Serve only uploaded profile images; the rest of wwwroot remains private.
var profileImagesFolder = Path.Combine(
    app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot"),
    "uploads", "profiles");
Directory.CreateDirectory(profileImagesFolder);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(profileImagesFolder),
    RequestPath = "/uploads/profiles",
    ContentTypeProvider = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider(
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".png"] = "image/png",
            [".webp"] = "image/webp"
        })
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.Run();
