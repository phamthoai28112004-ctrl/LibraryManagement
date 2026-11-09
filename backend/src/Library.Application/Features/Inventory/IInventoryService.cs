using Library.Application.Common;
using Library.Application.Features.Inventory.Dtos;

namespace Library.Application.Features.Inventory;

public interface IInventoryService
{
    Task<PagedResult<DotKiemKeDto>> ListAsync(PagingQuery query, CancellationToken cancellationToken = default);

    /// <summary>Tạo đợt và chốt danh sách cần kiểm: mọi bản sao SanSang/DangGiu có ViTriKe bắt đầu bằng PhamVi (rỗng = toàn kho).</summary>
    Task<DotKiemKeDto> CreateAsync(TaoDotKiemKeRequest request, CancellationToken cancellationToken = default);

    /// <summary>Tiến độ và một trang chi tiết: dòng quét gần nhất trước, dòng chưa quét xếp theo vị trí kệ.</summary>
    Task<DotKiemKeChiTietDto> GetAsync(int maDotKiemKe, PagingQuery query, CancellationToken cancellationToken = default);

    /// <summary>Quét một mã; quét lại được phép để sửa kết quả. Mã ngoài danh sách → thêm dòng Thừa.</summary>
    Task<KetQuaQuetKiemKeDto> ScanAsync(int maDotKiemKe, QuetKiemKeRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Dòng chưa quét → Thiếu. Khi áp dụng: Thiếu → BanSao Mat, Hư hỏng → BanSao HuHong; bản đang giữ thì thu hồi lượt giữ
    /// (DatTruoc về DangCho, YeuCauMuon → DaHuy, có thông báo).
    /// </summary>
    Task<KetQuaHoanTatKiemKeDto> CompleteAsync(int maDotKiemKe, HoanTatKiemKeRequest request, CancellationToken cancellationToken = default);
}
