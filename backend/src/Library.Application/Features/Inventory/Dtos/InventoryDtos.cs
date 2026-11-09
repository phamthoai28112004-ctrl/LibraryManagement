using Library.Application.Common;
using Library.Domain.Enums;

namespace Library.Application.Features.Inventory.Dtos;

public record TaoDotKiemKeRequest(string TenDot, string? PhamVi);

public record QuetKiemKeRequest(string MaCaBiet, KetQuaKiemKe? KetQua, string? GhiChu);

public record HoanTatKiemKeRequest(bool ApDungThayDoi);

/// <summary>Tiến độ tính trên danh sách cần kiểm (<c>TongSoCanKiem</c>, không gồm dòng Thừa).</summary>
public record DotKiemKeDto(
    int MaDotKiemKe,
    string TenDot,
    string? PhamVi,
    DateTime NgayBatDau,
    DateTime? NgayKetThuc,
    TrangThaiKiemKe TrangThai,
    int MaNguoiTao,
    string TenNguoiTao,
    int TongSoCanKiem,
    int SoDaQuet,
    int SoCoMat,
    int SoHuHong,
    int SoThieu,
    int SoThua);

public record ChiTietKiemKeDto(
    int MaBanSao,
    string MaCaBiet,
    int MaDauSach,
    string TenSach,
    string? ViTriKe,
    TrangThaiBanSao TrangThaiHeThong,
    TrangThaiBanSao TrangThaiHienTai,
    KetQuaKiemKe? KetQua,
    DateTime? ThoiGianQuet,
    string? GhiChu);

public record DotKiemKeChiTietDto(DotKiemKeDto Dot, PagedResult<ChiTietKiemKeDto> ChiTiets);

public record KetQuaQuetKiemKeDto(ChiTietKiemKeDto ChiTiet, DotKiemKeDto Dot);

/// <summary><c>SoBoQua</c>: bản Thiếu/Hư hỏng không đổi trạng thái vì bản sao đã rời SanSang/DangGiu sau khi tạo đợt (vd đã cho mượn).</summary>
public record KetQuaHoanTatKiemKeDto(
    DotKiemKeDto Dot,
    bool ApDungThayDoi,
    int SoChuyenMat,
    int SoChuyenHuHong,
    int SoBoQua,
    int SoLuotGiuBiThuHoi);
