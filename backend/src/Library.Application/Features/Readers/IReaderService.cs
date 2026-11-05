using Library.Application.Common;
using Library.Application.Features.Readers.Dtos;

namespace Library.Application.Features.Readers;

public interface IReaderService
{
    Task<PagedResult<ReaderListItemDto>> ListAsync(ReaderListQuery query, CancellationToken cancellationToken = default);

    Task<ReaderDetailDto> GetAsync(int maBanDoc, CancellationToken cancellationToken = default);

    /// <exception cref="Library.Domain.Exceptions.ConflictException">Số giấy tờ đã tồn tại.</exception>
    Task<ReaderDetailDto> CreateAsync(LuuBanDocRequest request, CancellationToken cancellationToken = default);

    /// <exception cref="Library.Domain.Exceptions.ConflictException">Số giấy tờ trùng bạn đọc khác.</exception>
    Task<ReaderDetailDto> UpdateAsync(int maBanDoc, LuuBanDocRequest request, CancellationToken cancellationToken = default);

    /// <summary>Cấp thẻ mới: thẻ hiện tại (nếu có) chuyển DaThayThe; hạn thẻ theo QD01.</summary>
    Task<TheThuVienDto> IssueCardAsync(int maBanDoc, CancellationToken cancellationToken = default);

    /// <summary><c>NgayHetHan = max(NgayHetHan, Today) + SoThangHieuLucThe tháng</c>; chỉ thẻ HoatDong.</summary>
    Task<TheThuVienDto> RenewCardAsync(int maThe, CancellationToken cancellationToken = default);

    Task<TheThuVienDto> LockCardAsync(int maThe, KhoaTheRequest request, CancellationToken cancellationToken = default);

    Task<TheThuVienDto> UnlockCardAsync(int maThe, CancellationToken cancellationToken = default);
}
