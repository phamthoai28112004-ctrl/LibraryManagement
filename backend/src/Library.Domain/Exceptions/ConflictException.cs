namespace Library.Domain.Exceptions;

/// <summary>Xung đột dữ liệu: trùng khóa, đang được sử dụng, tranh chấp đồng thời (HTTP 409).</summary>
public class ConflictException(string message) : DomainException(message);
