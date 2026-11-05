using Library.Domain.Enums;

namespace Library.Application.Features.Books.Dtos;

public record BanSaoDto(
    int MaBanSao,
    string MaCaBiet,
    int MaDauSach,
    string TenSach,
    string? ViTriKe,
    TrangThaiBanSao TrangThai,
    DateOnly NgayNhap,
    string? GhiChu);

/// <summary>Body POST /api/books/{id}/copies.</summary>
public record TaoBanSaoRequest(int SoLuong, string? ViTriKe, DateOnly? NgayNhap);

/// <summary>Body PUT /api/copies/{id}.</summary>
public record CapNhatBanSaoRequest(string? ViTriKe, string? GhiChu, TrangThaiBanSao TrangThai);
