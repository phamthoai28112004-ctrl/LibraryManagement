using System.Text.Json;
using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Application.Features.Admin;
using Library.Application.Features.BorrowRequests.Dtos;
using Library.Application.Features.Loans;
using Library.Application.Features.Loans.Dtos;
using Library.Application.Features.Reservations;
using Library.Domain.Entities;
using Library.Domain.Enums;
using Library.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Library.Application.Features.BorrowRequests;

public class BorrowRequestService(
    IAppDbContext db,
    ICauHinhService cauHinh,
    ICurrentUser currentUser,
    IClock clock,
    ILoanService loanService,
    IReservationService reservationService) : IBorrowRequestService
{
    public async Task<YeuCauMuonDto> CreateAsync(TaoYeuCauMuonRequest request, CancellationToken cancellationToken = default)
    {
        var maBanDoc = await BanDocHienTaiAsync(cancellationToken);
        var quyDinh = await cauHinh.LayQuyDinhAsync(cancellationToken);
        var maDauSach = request.MaDauSach;

        if (!await db.DauSachs.AnyAsync(d => d.MaDauSach == maDauSach && !d.DaXoa, cancellationToken))
            throw new NotFoundException("Không tìm thấy đầu sách.");

        var the = await TheHienTaiAsync(maBanDoc, cancellationToken);
        var danhGia = await loanService.DanhGiaDieuKienAsync(the, quyDinh, cancellationToken);
        var lyDo = new List<string>(danhGia.LyDo);

        // Yêu cầu đang chờ nhận cũng tính vào số cuốn; nếu đã đủ cuốn thì QD08 đã có lý do, không báo lặp.
        var soDangCho = await db.YeuCauMuons.CountAsync(
            y => y.MaBanDoc == maBanDoc && y.TrangThai == TrangThaiYeuCauMuon.ChoNhan, cancellationToken);
        if (danhGia.SoDangMuon < quyDinh.SoCuonToiDa && danhGia.SoDangMuon + soDangCho >= quyDinh.SoCuonToiDa)
            lyDo.Add($"Đang mượn {danhGia.SoDangMuon} cuốn và có {soDangCho} yêu cầu chờ nhận, đã đủ {quyDinh.SoCuonToiDa} cuốn.");

        if (lyDo.Count > 0) throw new BusinessRuleException("Bạn chưa đủ điều kiện đăng ký mượn.", lyDo);

        var banSao = await db.BanSaos
            .Where(b => b.MaDauSach == maDauSach && b.TrangThai == TrangThaiBanSao.SanSang)
            .OrderBy(b => b.MaBanSao)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new BusinessRuleException("Đầu sách đã hết bản sẵn sàng. Bạn có thể đặt trước.");

        // Hai yêu cầu cùng chọn một bản sao sẽ va vào RowVersion → 409.
        banSao.TrangThai = TrangThaiBanSao.DangGiu;
        var yeuCau = new YeuCauMuon
        {
            MaBanDoc = maBanDoc,
            BanSao = banSao,
            NgayYeuCau = clock.UtcNow,
            HanNhan = clock.UtcNow.AddDays(quyDinh.SoNgayNhanYeuCauMuon),
            TrangThai = TrangThaiYeuCauMuon.ChoNhan,
        };
        db.YeuCauMuons.Add(yeuCau);
        await db.SaveChangesAsync(cancellationToken);

        return await db.YeuCauMuons.AsNoTracking()
            .Where(y => y.MaYeuCau == yeuCau.MaYeuCau)
            .Select(BorrowRequestMappings.YeuCauMuonExpr)
            .FirstAsync(cancellationToken);
    }

    public async Task<PagedResult<YeuCauMuonDto>> ListMineAsync(PagingQuery query, CancellationToken cancellationToken = default)
    {
        var maBanDoc = await BanDocHienTaiAsync(cancellationToken);
        return await TrangAsync(db.YeuCauMuons.AsNoTracking().Where(y => y.MaBanDoc == maBanDoc), query, cancellationToken);
    }

    public async Task<PagedResult<YeuCauMuonDto>> ListAsync(BorrowRequestListQuery query, CancellationToken cancellationToken = default)
    {
        var yeuCaus = db.YeuCauMuons.AsNoTracking();
        if (query.TrangThai is { } trangThai) yeuCaus = yeuCaus.Where(y => y.TrangThai == trangThai);
        return await TrangAsync(yeuCaus, query, cancellationToken);
    }

    public async Task<PhieuMuonDto> FulfillAsync(int maYeuCau, CancellationToken cancellationToken = default)
    {
        var thuThu = currentUser.UserId ?? throw new ForbiddenException("Cần đăng nhập để giao sách.");
        var quyDinh = await cauHinh.LayQuyDinhAsync(cancellationToken);

        await using var tx = await db.BeginTransactionAsync(cancellationToken);

        var yeuCau = await db.YeuCauMuons
            .Include(y => y.BanSao)
            .FirstOrDefaultAsync(y => y.MaYeuCau == maYeuCau, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy yêu cầu mượn.");

        if (yeuCau.TrangThai != TrangThaiYeuCauMuon.ChoNhan)
            throw new BusinessRuleException("Yêu cầu mượn này đã kết thúc, không thể giao sách.");
        if (yeuCau.BanSao.TrangThai != TrangThaiBanSao.DangGiu)
            throw new BusinessRuleException($"Bản sao {yeuCau.BanSao.MaCaBiet} không còn được giữ cho yêu cầu này.");

        var the = await TheHienTaiAsync(yeuCau.MaBanDoc, cancellationToken);
        var danhGia = await loanService.DanhGiaDieuKienAsync(the, quyDinh, cancellationToken);
        if (danhGia.LyDo.Count > 0)
            throw new BusinessRuleException("Bạn đọc không đủ điều kiện mượn sách.", danhGia.LyDo);

        var hanTra = clock.Today.AddDays(quyDinh.SoNgayMuon);
        var phieu = new PhieuMuon
        {
            MaThe = the.MaThe,
            MaThuThu = thuThu,
            NgayMuon = clock.UtcNow,
            Nguon = NguonPhieuMuon.TrucTuyen,
            TrangThai = TrangThaiPhieuMuon.DangMuon,
        };
        phieu.ChiTiets.Add(new ChiTietPhieuMuon { BanSao = yeuCau.BanSao, HanTra = hanTra, TrangThai = TrangThaiChiTietMuon.DangMuon });
        yeuCau.BanSao.TrangThai = TrangThaiBanSao.DangMuon;
        yeuCau.TrangThai = TrangThaiYeuCauMuon.DaNhan;
        yeuCau.PhieuMuon = phieu;
        db.PhieuMuons.Add(phieu);
        await db.SaveChangesAsync(cancellationToken);

        db.NhatKys.Add(new NhatKy
        {
            MaNguoiDung = thuThu,
            HanhDong = "LapPhieuMuon",
            DoiTuong = "PhieuMuon",
            MaDoiTuong = phieu.MaPhieuMuon.ToString(),
            ThoiGian = clock.UtcNow,
            ChiTiet = JsonSerializer.Serialize(new
            {
                soThe = the.SoThe,
                maBanDoc = the.MaBanDoc,
                maYeuCau = yeuCau.MaYeuCau,
                hanTra = hanTra.ToString("yyyy-MM-dd"),
                banSao = new[] { yeuCau.BanSao.MaCaBiet },
            }),
        });
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return await loanService.GetAsync(phieu.MaPhieuMuon, cancellationToken);
    }

    public async Task CancelAsync(int maYeuCau, CancellationToken cancellationToken = default)
    {
        var nguoiThucHien = currentUser.UserId ?? throw new ForbiddenException("Cần đăng nhập để hủy yêu cầu mượn.");

        var yeuCau = await db.YeuCauMuons
            .Include(y => y.BanDoc)
            .Include(y => y.BanSao)
            .FirstOrDefaultAsync(y => y.MaYeuCau == maYeuCau, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy yêu cầu mượn.");

        var laNhanVien = currentUser.IsInRole(Roles.Admin) || currentUser.IsInRole(Roles.ThuThu);
        if (!laNhanVien && yeuCau.BanDoc.MaNguoiDung != nguoiThucHien)
            throw new ForbiddenException("Bạn chỉ được hủy yêu cầu mượn của chính mình.");

        if (yeuCau.TrangThai != TrangThaiYeuCauMuon.ChoNhan)
            throw new BusinessRuleException("Yêu cầu mượn này đã kết thúc, không thể hủy.");

        yeuCau.TrangThai = TrangThaiYeuCauMuon.DaHuy;
        await GiaiPhongBanSaoAsync(yeuCau, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> XuLyQuaHanNhanAsync(CancellationToken cancellationToken = default)
    {
        var bayGio = clock.UtcNow;
        var quaHan = await db.YeuCauMuons
            .Include(y => y.BanSao)
            .Where(y => y.TrangThai == TrangThaiYeuCauMuon.ChoNhan && y.HanNhan < bayGio)
            .OrderBy(y => y.HanNhan).ThenBy(y => y.MaYeuCau)
            .ToListAsync(cancellationToken);

        foreach (var yeuCau in quaHan)
        {
            yeuCau.TrangThai = TrangThaiYeuCauMuon.HetHan;
            await GiaiPhongBanSaoAsync(yeuCau, cancellationToken);
            // Lưu từng lượt: nhiều bản cùng đầu sách không được chuyển trùng cho một người đặt trước.
            await db.SaveChangesAsync(cancellationToken);
        }

        return quaHan.Count;
    }

    private async Task GiaiPhongBanSaoAsync(YeuCauMuon yeuCau, CancellationToken cancellationToken)
    {
        if (yeuCau.BanSao.TrangThai == TrangThaiBanSao.DangGiu)
            await reservationService.XuLyBanSaoDuocTraAsync(yeuCau.BanSao, cancellationToken);
    }

    private Task<PagedResult<YeuCauMuonDto>> TrangAsync(IQueryable<YeuCauMuon> yeuCaus, PagingQuery query, CancellationToken cancellationToken)
        => PagedResult<YeuCauMuonDto>.CreateAsync(
            yeuCaus.OrderByDescending(y => y.NgayYeuCau).ThenByDescending(y => y.MaYeuCau)
                .Select(BorrowRequestMappings.YeuCauMuonExpr),
            query, cancellationToken);

    private async Task<int> BanDocHienTaiAsync(CancellationToken cancellationToken)
    {
        var maNguoiDung = currentUser.UserId ?? throw new ForbiddenException("Cần đăng nhập để đăng ký mượn.");
        return await db.BanDocs.AsNoTracking()
                   .Where(b => b.MaNguoiDung == maNguoiDung)
                   .Select(b => (int?)b.MaBanDoc)
                   .FirstOrDefaultAsync(cancellationToken)
               ?? throw new NotFoundException("Tài khoản chưa liên kết với hồ sơ bạn đọc.");
    }

    private async Task<TheThuVien> TheHienTaiAsync(int maBanDoc, CancellationToken cancellationToken)
        => await db.TheThuViens.Include(t => t.BanDoc)
               .FirstOrDefaultAsync(t => t.MaBanDoc == maBanDoc && t.TrangThai != TrangThaiThe.DaThayThe, cancellationToken)
           ?? throw new BusinessRuleException("Bạn đọc chưa có thẻ thư viện.");
}
