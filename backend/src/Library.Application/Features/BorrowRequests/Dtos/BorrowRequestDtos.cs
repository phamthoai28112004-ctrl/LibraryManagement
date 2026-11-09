using Library.Application.Common;
using Library.Domain.Enums;

namespace Library.Application.Features.BorrowRequests.Dtos;

public class BorrowRequestListQuery : PagingQuery
{
    public TrangThaiYeuCauMuon? TrangThai { get; set; }
}

public record TaoYeuCauMuonRequest(int MaDauSach);

public record YeuCauMuonDto(
    int MaYeuCau,
    int MaBanDoc,
    string HoTenBanDoc,
    int MaBanSao,
    string MaCaBiet,
    int MaDauSach,
    string TenSach,
    DateTime NgayYeuCau,
    DateTime HanNhan,
    TrangThaiYeuCauMuon TrangThai,
    int? MaPhieuMuon);
