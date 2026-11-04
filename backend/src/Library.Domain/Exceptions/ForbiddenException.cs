namespace Library.Domain.Exceptions;

/// <summary>Không có quyền thao tác trên đối tượng (HTTP 403).</summary>
public class ForbiddenException(string message = "Bạn không có quyền thực hiện thao tác này.") : DomainException(message);
