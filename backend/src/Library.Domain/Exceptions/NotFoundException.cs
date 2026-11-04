namespace Library.Domain.Exceptions;

/// <summary>Không tìm thấy đối tượng (HTTP 404).</summary>
public class NotFoundException(string message) : DomainException(message);
