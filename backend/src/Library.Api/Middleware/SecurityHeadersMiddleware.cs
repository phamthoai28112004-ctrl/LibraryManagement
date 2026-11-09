namespace Library.Api.Middleware;

/// <summary>Header bảo mật cho trang demo/production (Development không dùng vì Vite và Swagger cần nới lỏng).</summary>
public class SecurityHeadersMiddleware(RequestDelegate next)
{
    // style-src cần 'unsafe-inline' vì Ant Design sinh CSS lúc chạy; script chỉ được tải từ chính site.
    private const string ContentSecurityPolicy =
        "default-src 'self'; " +
        "script-src 'self'; " +
        "style-src 'self' 'unsafe-inline'; " +
        "img-src 'self' data: blob:; " +
        "font-src 'self' data:; " +
        "connect-src 'self'; " +
        "object-src 'none'; " +
        "base-uri 'self'; " +
        "form-action 'self'; " +
        "frame-ancestors 'none'";

    public Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers;
        headers.ContentSecurityPolicy = ContentSecurityPolicy;
        headers.XContentTypeOptions = "nosniff";
        headers.XFrameOptions = "DENY";
        return next(context);
    }
}
