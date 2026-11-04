using System.Text.Json;
using Library.Api.Common;
using Library.Domain.Exceptions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Library.Api.Middleware;

public class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    // Mã lỗi SQL Server: vi phạm unique constraint / unique index.
    private static readonly int[] UniqueViolationNumbers = [2601, 2627];

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // Client đã hủy request: không phải lỗi hệ thống.
            logger.LogDebug("Request bị hủy bởi client: {Path}", context.Request.Path);
        }
        catch (Exception ex)
        {
            if (context.Response.HasStarted) throw;

            var (status, body) = Map(ex);
            if (status >= 500)
                logger.LogError(ex, "Lỗi không xử lý được tại {Method} {Path}", context.Request.Method, context.Request.Path);
            else
                logger.LogInformation("{Type} tại {Method} {Path}: {Message}", ex.GetType().Name, context.Request.Method, context.Request.Path, ex.Message);

            context.Response.Clear();
            context.Response.StatusCode = status;
            await context.Response.WriteAsJsonAsync(body, JsonSerializerOptions.Web);
        }
    }

    private static (int Status, ApiResponse<object> Body) Map(Exception ex) => ex switch
    {
        BusinessRuleException e => (StatusCodes.Status400BadRequest,
            ApiResponse.Fail(e.Message, e.Errors.Select(m => new ApiErrorItem(null, m)).ToList())),
        NotFoundException e => (StatusCodes.Status404NotFound, ApiResponse.Fail(e.Message)),
        ForbiddenException e => (StatusCodes.Status403Forbidden, ApiResponse.Fail(e.Message)),
        ConflictException e => (StatusCodes.Status409Conflict, ApiResponse.Fail(e.Message)),
        DbUpdateConcurrencyException => (StatusCodes.Status409Conflict,
            ApiResponse.Fail("Dữ liệu vừa được người khác thay đổi. Vui lòng tải lại và thử lại.")),
        DbUpdateException { InnerException: SqlException sql } when UniqueViolationNumbers.Contains(sql.Number) =>
            (StatusCodes.Status409Conflict, ApiResponse.Fail("Dữ liệu bị trùng với bản ghi đã có.")),
        _ => (StatusCodes.Status500InternalServerError,
            ApiResponse.Fail("Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau.")),
    };
}
