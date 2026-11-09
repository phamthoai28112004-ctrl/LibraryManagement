using System.Linq.Expressions;
using Library.Application.Features.BorrowRequests.Dtos;
using Library.Domain.Entities;

namespace Library.Application.Features.BorrowRequests;

public static class BorrowRequestMappings
{
    public static readonly Expression<Func<YeuCauMuon, YeuCauMuonDto>> YeuCauMuonExpr = y => new YeuCauMuonDto(
        y.MaYeuCau,
        y.MaBanDoc,
        y.BanDoc.HoTen,
        y.MaBanSao,
        y.BanSao.MaCaBiet,
        y.BanSao.MaDauSach,
        y.BanSao.DauSach.TenSach,
        y.NgayYeuCau,
        y.HanNhan,
        y.TrangThai,
        y.MaPhieuMuon);
}
