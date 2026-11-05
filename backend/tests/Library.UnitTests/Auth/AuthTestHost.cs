using Library.Application;
using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Infrastructure;
using Library.Infrastructure.Persistence;
using Library.Infrastructure.Persistence.Seed;
using Library.UnitTests.Catalog;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Library.UnitTests.Auth;

/// <summary>Dựng DI thật (Identity, service, seeder) trên SQLite in-memory; chỉ thay email sender và CurrentUser.</summary>
public sealed class AuthTestHost : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly ServiceProvider _root;

    public FakeEmailSender Emails { get; } = new();
    public FakeCurrentUser CurrentUser { get; } = new();
    public FakeFileStorage Files { get; } = new();
    public CommandLog Commands { get; } = new();
    public TestClock Clock { get; } = new();

    public AuthTestHost()
    {
        _connection.Open();

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = "LibraryApi",
            ["Jwt:Audience"] = "LibraryClient",
            ["Jwt:Key"] = "khoa-bi-mat-dung-cho-unit-test-0123456789",
            ["Jwt:ExpiresHours"] = "8",
            ["Frontend:BaseUrl"] = "http://localhost:5173",
        }).Build();

        var services = new ServiceCollection();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));
        services.AddDataProtection(); // Web host tự đăng ký; test phải thêm cho token đặt lại mật khẩu.
        services.AddApplication();
        services.AddInfrastructure("Server=unused", configuration, isDevelopment: true, o => o.UseSqlite(_connection).AddInterceptors(Commands));

        services.RemoveAll<IEmailSender>();
        services.AddSingleton<IEmailSender>(Emails);
        services.RemoveAll<IFileStorage>();
        services.AddSingleton<IFileStorage>(Files);
        services.RemoveAll<ICurrentUser>();
        services.AddSingleton<ICurrentUser>(CurrentUser);
        services.RemoveAll<IClock>();
        services.AddSingleton<IClock>(Clock);

        _root = services.BuildServiceProvider();

        using var scope = _root.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // SQLite không sinh cột rowversion như SQL Server nên cột NOT NULL sẽ làm INSERT BanSao lỗi.
        // Tạo schema từ model nhưng thêm DEFAULT ngẫu nhiên cho RowVersion.
        var script = db.Database.GenerateCreateScript()
            .Replace("\"RowVersion\" BLOB NOT NULL", "\"RowVersion\" BLOB NOT NULL DEFAULT (randomblob(8))");
        using var command = _connection.CreateCommand();
        command.CommandText = script;
        command.ExecuteNonQuery();
    }

    public AsyncServiceScope NewScope() => _root.CreateAsyncScope();

    /// <summary>Seed đầy đủ như Development: nền + danh mục/đầu sách + bạn đọc.</summary>
    public async Task SeedAsync()
    {
        await using var scope = NewScope();
        await scope.ServiceProvider.GetRequiredService<DataSeeder>().SeedAsync();
    }

    /// <summary>Chỉ vai trò, tài khoản admin/thuthu và CauHinh (đủ cho test xác thực/quản trị).</summary>
    public async Task SeedNenAsync()
    {
        await using var scope = NewScope();
        await scope.ServiceProvider.GetRequiredService<DataSeeder>().SeedNenAsync();
    }

    public void Dispose()
    {
        _root.Dispose();
        _connection.Dispose();
    }
}

/// <summary>Đồng hồ giả: mặc định bằng giờ hiện tại, test có thể tua bằng <see cref="UtcNow"/>.</summary>
public class TestClock : IClock
{
    public DateTime UtcNow { get; set; } = DateTime.UtcNow;
    public DateOnly Today => VnTime.NgayVn(UtcNow);
}

public class FakeEmailSender : IEmailSender
{
    public List<(string To, string Subject, string Body)> Sent { get; } = [];

    public Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        Sent.Add((to, subject, htmlBody));
        return Task.CompletedTask;
    }
}

public class FakeCurrentUser : ICurrentUser
{
    private readonly List<string> _roles = [];

    public bool IsAuthenticated => UserId is not null;
    public int? UserId { get; private set; }
    public IReadOnlyCollection<string> Roles => _roles;
    public bool IsInRole(string role) => _roles.Contains(role);

    public void DangNhap(int userId, params string[] roles)
    {
        UserId = userId;
        _roles.Clear();
        _roles.AddRange(roles);
    }
}
