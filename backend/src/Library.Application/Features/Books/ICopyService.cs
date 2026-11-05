using Library.Application.Features.Books.Dtos;

namespace Library.Application.Features.Books;

public interface ICopyService
{
    /// <summary>Toàn bộ bản sao của một đầu sách (kể cả thanh lý/mất), sắp theo mã cá biệt.</summary>
    Task<IReadOnlyList<BanSaoDto>> ListByBookAsync(int maDauSach, CancellationToken cancellationToken = default);

    Task<BanSaoDto> GetByCodeAsync(string maCaBiet, CancellationToken cancellationToken = default);

    /// <summary>Nhập <c>SoLuong</c> bản sao mới trạng thái SanSang, tự sinh MaCaBiet "CB" + 6 chữ số.</summary>
    Task<IReadOnlyList<BanSaoDto>> CreateAsync(int maDauSach, TaoBanSaoRequest request, CancellationToken cancellationToken = default);

    /// <summary>Sửa vị trí/ghi chú; đổi trạng thái chỉ giữa SanSang/HuHong/ThanhLy/Mat và chỉ khi bản sao không đang mượn/giữ.</summary>
    Task<BanSaoDto> UpdateAsync(int maBanSao, CapNhatBanSaoRequest request, CancellationToken cancellationToken = default);
}
