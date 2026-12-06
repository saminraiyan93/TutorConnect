using BLL;
using BLL.Service;
using DAL.EF;
using DAL.Repository;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;  // authentication authorization
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using System.Threading.RateLimiting;
using DAL.EF.Tables;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();


// DI for DbContext
var connectionString = builder.Configuration.GetConnectionString("DBConn");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "The database connection string is not configured. Set ConnectionStrings__DBConn for the current environment.");
}

builder.Services.AddDbContext<TutorConnectContext>(opt =>
{
    opt.UseSqlServer(connectionString);
});

// DI For AutoMapper
builder.Services.AddAutoMapper(typeof(MappingProfile));

// Add Scope
builder.Services.AddScoped<CourseRepo>();
builder.Services.AddScoped<UserRepo>();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<DepartmentRepo>();
builder.Services.AddScoped<StudentRequestRepo>();
builder.Services.AddScoped<TutorOfferingRepo>();
builder.Services.AddScoped<AdminDashboardRepo>();
builder.Services.AddScoped<AdminUserRepo>();
builder.Services.AddScoped<AdminPostRepo>();
builder.Services.AddScoped<AdminCatalogRepo>();
builder.Services.AddScoped<AdminReportRepo>();

builder.Services.AddScoped<CourseService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<PasswordService>();
builder.Services.AddScoped<DepartmentService>();
builder.Services.AddScoped<StudentRequestService>();
builder.Services.AddScoped<TutorOfferingService>();
builder.Services.AddScoped<AdminDashboardService>();
builder.Services.AddScoped<AdminUserService>();
builder.Services.AddScoped<AdminPostService>();
builder.Services.AddScoped<AdminCatalogService>();
builder.Services.AddScoped<AdminReportService>();

// MVC 
builder.Services.AddScoped<LoginService>();

// Session Config.
builder.Services.AddDistributedMemoryCache(); // Stores session data in RAM
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(10080); // Session expiration 
    options.Cookie.HttpOnly = true; // Protects the session cookie from client-side scripts
    options.Cookie.IsEssential = true; // Crucial for GDPR/cookie consent compliance
});


// Authenticatino Cookie Config.
builder.Services
    .AddAuthentication("MyCookieAuth")
    .AddCookie("MyCookieAuth", options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";

        options.Cookie.Name = "TutorConnect.UserAuth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.Cookie.SameSite = SameSiteMode.Lax;

        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = false;

        options.Events.OnRedirectToLogin = context =>
        {
            var redirectUri = QueryHelpers.AddQueryString(
                context.RedirectUri,
                "message",
                "login-required");

            context.Response.Redirect(redirectUri);
            return Task.CompletedTask;
        };

        options.Events.OnValidatePrincipal = async context =>
        {
            var userIdValue = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var userService = context.HttpContext.RequestServices.GetRequiredService<UserService>();

            if (!int.TryParse(userIdValue, out var userId) || !userService.IsAccountActive(userId))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync("MyCookieAuth");
                context.HttpContext.Session.Clear();
            }
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = (context, cancellationToken) =>
    {
        var path = context.HttpContext.Request.Path.Value;
        var redirectPath = "/Account/Login";
        var message = "too-many-requests";
        var retryAfter = "60";

        if (path == "/Account/Registration")
        {
            redirectPath = "/Account/Registration";
            message = "too-many-registrations";
            retryAfter = "900";
        }
        else if (path == "/Account/UpdateProfilePassword")
        {
            redirectPath = "/Account/Profile";
            message = "too-many-password-updates";
            retryAfter = "900";
        }
        else if (path == "/Tutor/PostTutoringRequest")
        {
            redirectPath = "/Tutor/PostTutoringRequest";
            message = "too-many-tutor-offers";
            retryAfter = "900";
        }
        else if (path == "/Student/PostStudentRequest")
        {
            redirectPath = "/Student/PostStudentRequest";
            message = "too-many-student-requests";
            retryAfter = "900";
        }

        context.HttpContext.Response.Headers.RetryAfter = retryAfter;
        var redirectUri = QueryHelpers.AddQueryString(redirectPath, "message", message);

        context.HttpContext.Response.Redirect(redirectUri);
        return ValueTask.CompletedTask;
    };

    options.AddPolicy("login", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            partition => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.AddPolicy("registration", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            partition => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.AddPolicy("profile-password", httpContext =>
    {
        var userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var ipAddress = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var partitionKey = string.IsNullOrWhiteSpace(userId)
            ? ipAddress
            : userId + ":" + ipAddress;

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey,
            partition => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });

    options.AddPolicy("tutor-offer-post", httpContext =>
    {
        var userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var ipAddress = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var partitionKey = string.IsNullOrWhiteSpace(userId)
            ? ipAddress
            : userId + ":" + ipAddress;

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey,
            partition => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });

    options.AddPolicy("student-request-post", httpContext =>
    {
        var userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var ipAddress = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var partitionKey = string.IsNullOrWhiteSpace(userId)
            ? ipAddress
            : userId + ":" + ipAddress;

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey,
            partition => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });
});



var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseRateLimiter();

// Enable Session middleware
app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");

app.Run();
