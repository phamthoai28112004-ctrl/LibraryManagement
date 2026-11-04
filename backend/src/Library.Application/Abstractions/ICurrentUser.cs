namespace Library.Application.Abstractions;

/// <summary>Người dùng của request hiện tại, lấy từ JWT. Không tin id do client gửi.</summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    /// <summary>Id NguoiDung; null nếu chưa đăng nhập.</summary>
    int? UserId { get; }

    IReadOnlyCollection<string> Roles { get; }

    bool IsInRole(string role);
}
