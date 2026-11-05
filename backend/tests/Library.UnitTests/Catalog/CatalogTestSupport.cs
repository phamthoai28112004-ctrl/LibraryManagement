using System.Data.Common;
using Library.Application.Abstractions;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Library.UnitTests.Catalog;

/// <summary>Ghi lại mọi câu lệnh SQL đã chạy, dùng để khẳng định truy vấn không bị N+1.</summary>
public class CommandLog : DbCommandInterceptor
{
    public List<string> Statements { get; } = [];

    public void Clear() => Statements.Clear();

    public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        Statements.Add(command.CommandText);
        return result;
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        Statements.Add(command.CommandText);
        return ValueTask.FromResult(result);
    }
}

/// <summary>Lưu tệp trong bộ nhớ.</summary>
public class FakeFileStorage : IFileStorage
{
    public Dictionary<string, byte[]> Files { get; } = [];
    public List<string> Deleted { get; } = [];

    public async Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken cancellationToken = default)
    {
        using var ms = new MemoryStream();
        await content.CopyToAsync(ms, cancellationToken);
        var path = $"/uploads/{folder}/{Guid.NewGuid():N}{extension}";
        Files[path] = ms.ToArray();
        return path;
    }

    public Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default)
    {
        Files.Remove(relativePath);
        Deleted.Add(relativePath);
        return Task.CompletedTask;
    }
}
