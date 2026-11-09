using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Application.Features.Admin;
using Library.Domain.Entities;
using Library.Infrastructure.BackgroundJobs;
using Library.Infrastructure.Identity;
using Library.Infrastructure.Persistence;
using Library.Infrastructure.Persistence.Seed;
using Library.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Library.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString,
        IConfiguration configuration,
        bool isDevelopment,
        Action<DbContextOptionsBuilder>? configureDb = null)
    {
        // configureDb chỉ để test thay provider (SQLite in-memory).
        services.AddDbContext<AppDbContext>(options =>
        {
            if (configureDb is null) options.UseSqlServer(connectionString);
            else configureDb(options);
        });
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        services.AddIdentityCore<NguoiDung>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireDigit = true;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.AllowedForNewUsers = true;
                options.User.RequireUniqueEmail = true;
                options.Tokens.PasswordResetTokenProvider = TokenOptions.DefaultProvider;
            })
            .AddRoles<VaiTro>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders()
            .Services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromHours(2));

        services.AddMemoryCache();
        services.AddSingleton<IClock, SystemClock>();
        services.AddScoped<ICauHinhService, CauHinhService>();

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<FrontendOptions>(configuration.GetSection(FrontendOptions.SectionName));
        services.Configure<SmtpOptions>(configuration.GetSection(SmtpOptions.SectionName));
        services.Configure<FileStorageOptions>(configuration.GetSection(FileStorageOptions.SectionName));
        services.AddScoped<IFileStorage, LocalFileStorage>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddSingleton<IExcelExporter, ClosedXmlExcelExporter>();

        // Development chỉ ghi email ra log; môi trường khác gửi qua SMTP (MailKit).
        if (isDevelopment) services.AddScoped<IEmailSender, LogEmailSender>();
        else services.AddScoped<IEmailSender, SmtpEmailSender>();

        services.AddScoped<CatalogSeeder>();
        services.AddScoped<ReaderSeeder>();
        services.AddScoped<LoanSeeder>();
        services.AddScoped<ReservationSeeder>();
        services.AddScoped<DataSeeder>();

        services.AddSingleton<DailyJobService>();
        services.AddHostedService(sp => sp.GetRequiredService<DailyJobService>());

        return services;
    }
}

