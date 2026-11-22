using System.Text;
using System.Threading.RateLimiting;
using Library.Api.Common;
using Library.Api.Middleware;
using Library.Application;
using Library.Application.Abstractions;
using Library.Infrastructure;
using Library.Infrastructure.Persistence;
using Library.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services));

var configuration = builder.Configuration;

// ---- Services ----
builder.Services.AddApplication();
builder.Services.AddInfrastructure(
    configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Thiếu ConnectionStrings:Default."),
    configuration,
    builder.Environment.IsDevelopment());

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

builder.Services
    .AddControllers(options => options.Filters.Add<ValidationFilter>())
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new UtcDateTimeJsonConverter()))
    .ConfigureApiBehaviorOptions(options =>
    {
        // Lỗi binding (JSON sai, kiểu dữ liệu sai...) cũng trả đúng định dạng ApiResponse.
        options.InvalidModelStateResponseFactory = ctx =>
        {
            var errors = ctx.ModelState
                .Where(e => e.Value?.Errors.Count > 0)
                .SelectMany(e => e.Value!.Errors.Select(x => new ApiErrorItem(
                    string.IsNullOrEmpty(e.Key) || e.Key == "$" ? null : e.Key.TrimStart('$', '.'),
                    string.IsNullOrWhiteSpace(x.ErrorMessage) ? "Giá trị không hợp lệ." : x.ErrorMessage)))
                .ToList();
            return new BadRequestObjectResult(ApiResponse.Fail("Dữ liệu không hợp lệ.", errors));
        };
    });

// JWT (HMAC-SHA256). Jwt:Key lấy từ user-secrets / biến môi trường, không commit.
var jwtKey = configuration["Jwt:Key"];
// dotnet ef build host ở môi trường Production (không đọc user-secrets) nên bỏ qua kiểm tra khi chạy dưới công cụ ef.
var isEfTooling = System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name == "ef";
if (!isEfTooling && (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32))
    throw new InvalidOperationException("Thiếu Jwt:Key (>= 32 ký tự). Đặt bằng: dotnet user-secrets set \"Jwt:Key\" \"<chuỗi ngẫu nhiên>\" --project backend/src/Library.Api");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = configuration["Jwt:Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey ?? string.Empty)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = "name",
            RoleClaimType = "role",
        };
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async ctx =>
            {
                ctx.HandleResponse();
                ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await ctx.Response.WriteAsJsonAsync(ApiResponse.Fail("Bạn chưa đăng nhập hoặc phiên đăng nhập đã hết hạn."));
            },
            OnForbidden = async ctx =>
            {
                ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                await ctx.Response.WriteAsJsonAsync(ApiResponse.Fail("Bạn không có quyền thực hiện thao tác này."));
            },
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("ThuThuTroLen", policy => policy.RequireRole("Admin", "ThuThu"))
    .AddPolicy("ChiAdmin", policy => policy.RequireRole("Admin"));

var corsOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
if (corsOrigins.Length > 0)
{
    builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
        policy.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod()));
}

// Giới hạn 10 request/phút/IP cho /api/auth/*.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (ctx, ct) =>
        await ctx.HttpContext.Response.WriteAsJsonAsync(
            ApiResponse.Fail("Bạn thao tác quá nhanh. Vui lòng thử lại sau ít phút."), ct);
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(http =>
        http.Request.Path.StartsWithSegments("/api/auth")
            ? RateLimitPartition.GetFixedWindowLimiter(
                http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) })
            : RateLimitPartition.GetNoLimiter("none"));
});

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = "Library Management API";
        document.Info.Version = "v1";
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Dán JWT nhận được từ /api/auth/login (không cần gõ tiền tố Bearer).",
        };
        return Task.CompletedTask;
    });
    options.AddOperationTransformer((operation, context, _) =>
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
        if (metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any())
        {
            operation.Security ??= [];
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = [],
            });
        }
        return Task.CompletedTask;
    });
});

var app = builder.Build();

// ---- Pipeline ----
app.UseMiddleware<ExceptionHandlingMiddleware>();
if (!app.Environment.IsDevelopment()) app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseSerilogRequestLogging();
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseSeedCovers();
if (corsOrigins.Length > 0) app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Library Management API v1");
        options.RoutePrefix = "swagger";
    });

    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    if (configuration.GetValue<bool>("Seed:Enabled"))
        await scope.ServiceProvider.GetRequiredService<DataSeeder>().SeedAsync();
}

app.MapFallbackToFile("index.html");

app.Run();

public partial class Program;

