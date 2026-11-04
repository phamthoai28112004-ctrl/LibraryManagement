using System.Security.Claims;
using Library.Application.Abstractions;

namespace Library.Api.Common;

public class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public int? UserId
    {
        get
        {
            // MapInboundClaims = false nên claim vẫn giữ tên "sub"; dự phòng NameIdentifier.
            var value = Principal?.FindFirstValue("sub") ?? Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(value, out var id) ? id : null;
        }
    }

    public IReadOnlyCollection<string> Roles
        => Principal?.FindAll("role").Concat(Principal.FindAll(ClaimTypes.Role)).Select(c => c.Value).Distinct().ToList() ?? [];

    public bool IsInRole(string role) => Principal?.IsInRole(role) == true;
}
