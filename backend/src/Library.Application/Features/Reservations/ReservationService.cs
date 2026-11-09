using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Application.Features.Admin;
using Library.Application.Features.Notifications;
using Library.Application.Features.Reservations.Dtos;
using Library.Domain.Entities;
using Library.Domain.Enums;
using Library.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Library.Application.Features.Reservations;

public class ReservationService(
    IAppDbContext db,
    ICauHinhService cauHinh,
    ICurrentUser currentUser,
    IClock clock,
    INotificationService notifications) : IReservationService
{
    public async Task<KetQuaDatTruocDto> CreateAsync(TaoDatTruocRequest request, CancellationToken cancellationToken = default)
    {
        var maBanDoc = await BanDocHienTaiAsync(cancellationToken);
        var quyDinh = await cauHinh.LayQuyDinhAsync(cancellationToken);
        var maDauSach = request.MaDauSach;

        if (!await db.DauSachs.AnyAsync(d => d.MaDauSach == maDauSach && !d.DaXoa, cancellationToken))
            throw new NotFoundException("Không tìm thấy đầu sách.");

        if (await db.BanSaos.AnyAsync(b => b.MaDauSach == maDauSach && b.TrangThai == TrangThaiBanSao.SanSang, cancellationToken))
            throw new BusinessRuleException("Đầu sách vẫn còn bản sẵn sàng, không cần đặt trước. Hãy đăng ký mượn.");

        var hoatDong = db.DatTruocs.Where(d => d.MaBanDoc == maBanDoc
            && (d.TrangThai == TrangThaiDatTruoc.DangCho || d.TrangThai == TrangThaiDatTruoc.DangGiuSach));

        if (await hoatDong.AnyAsync(d => d.MaDauSach == maDauSach, cancellationToken))
            throw new BusinessRuleException("Bạn đã đặt trước đầu sách này.");

        var dangMuon = await db.ChiTietPhieuMuons.AnyAsync(
            c => c.PhieuMuon.TheThuVien.MaBanDoc == maBanDoc && c.BanSao.MaDauSach == maDauSach
                 && (c.TrangThai == TrangThaiChiTietMuon.DangMuon || c.TrangThai == TrangThaiChiTietMuon.QuaHan),
            cancellationToken);
        if (dangMuon) throw new BusinessRuleException("Bạn đang mượn đầu sách này nên không thể đặt trước.");

        if (await hoatDong.CountAsync(cancellationToken) >= quyDinh.SoDatTruocToiDa)
            throw new BusinessRuleException($"Bạn đã có đủ {quyDinh.SoDatTruocToiDa} đặt trước đang hoạt động.");

        var datTruoc = new DatTruoc
        {
            MaBanDoc = maBanDoc,
            MaDauSach = maDauSach,
            NgayDat = clock.UtcNow,
            TrangThai = TrangThaiDatTruoc.DangCho,
        };
        db.DatTruocs.Add(datTruoc);
        await db.SaveChangesAsync(cancellationToken);

        var dto = await db.DatTruocs.AsNoTracking()
            .Where(d => d.MaDatTruoc == datTruoc.MaDatTruoc)
            .Select(ReservationMappings.DatTruocExpr(db.DatTruocs))
            .FirstAsync(cancellationToken);
        return new KetQuaDatTruocDto(dto, dto.ViTri ?? 1);
    }

    public async Task<PagedResult<DatTruocDto>> ListMineAsync(PagingQuery query, CancellationToken cancellationToken = default)
    {
        var maBanDoc = await BanDocHienTaiAsync(cancellationToken);
        return await TrangAsync(db.DatTruocs.AsNoTracking().Where(d => d.MaBanDoc == maBanDoc), query, cancellationToken);
    }

    public async Task<PagedResult<DatTruocDto>> ListAsync(ReservationListQuery query, CancellationToken cancellationToken = default)
    {
        var datTruocs = db.DatTruocs.AsNoTracking();
        if (query.TrangThai is { } trangThai) datTruocs = datTruocs.Where(d => d.TrangThai == trangThai);
        if (query.MaDauSach is { } maDauSach) datTruocs = datTruocs.Where(d => d.MaDauSach == maDauSach);
        return await TrangAsync(datTruocs, query, cancellationToken);
    }

    public async Task CancelAsync(int maDatTruoc, CancellationToken cancellationToken = default)
    {
        var nguoiThucHien = currentUser.UserId ?? throw new ForbiddenException("Cần đăng nhập để hủy đặt trước.");

        var datTruoc = await db.DatTruocs
            .Include(d => d.BanDoc)
            .Include(d => d.BanSaoGiu)
            .FirstOrDefaultAsync(d => d.MaDatTruoc == maDatTruoc, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy đặt trước.");

        var laNhanVien = currentUser.IsInRole(Roles.Admin) || currentUser.IsInRole(Roles.ThuThu);
        if (!laNhanVien && datTruoc.BanDoc.MaNguoiDung != nguoiThucHien)
            throw new ForbiddenException("Bạn chỉ được hủy đặt trước của chính mình.");

        if (datTruoc.TrangThai is not (TrangThaiDatTruoc.DangCho or TrangThaiDatTruoc.DangGiuSach))
            throw new BusinessRuleException("Đặt trước này đã kết thúc, không thể hủy.");

        var dangGiu = datTruoc.TrangThai == TrangThaiDatTruoc.DangGiuSach;
        datTruoc.TrangThai = TrangThaiDatTruoc.DaHuy;
        if (dangGiu) await GiaiPhongBanSaoGiuAsync(datTruoc, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> XuLyHetHanGiuAsync(CancellationToken cancellationToken = default)
    {
        var bayGio = clock.UtcNow;
        var hetHan = await db.DatTruocs
            .Include(d => d.BanSaoGiu)
            .Where(d => d.TrangThai == TrangThaiDatTruoc.DangGiuSach && d.HanGiu != null && d.HanGiu < bayGio)
            .OrderBy(d => d.HanGiu).ThenBy(d => d.MaDatTruoc)
            .ToListAsync(cancellationToken);

        foreach (var datTruoc in hetHan)
        {
            datTruoc.TrangThai = TrangThaiDatTruoc.HetHan;
            await GiaiPhongBanSaoGiuAsync(datTruoc, cancellationToken);
            // Lưu từng lượt: nếu hai bản cùng đầu sách hết hạn, lượt sau phải thấy người đầu hàng chờ đã được nhận sách.
            await db.SaveChangesAsync(cancellationToken);
        }

        return hetHan.Count;
    }

    public async Task<bool> XuLyBanSaoDuocTraAsync(BanSao banSao, CancellationToken cancellationToken = default)
    {
        var datTruoc = await db.DatTruocs
            .Include(d => d.BanDoc)
            .Where(d => d.MaDauSach == banSao.MaDauSach && d.TrangThai == TrangThaiDatTruoc.DangCho)
            .OrderBy(d => d.NgayDat).ThenBy(d => d.MaDatTruoc)
            .FirstOrDefaultAsync(cancellationToken);

        if (datTruoc is null)
        {
            banSao.TrangThai = TrangThaiBanSao.SanSang;
            return false;
        }

        var quyDinh = await cauHinh.LayQuyDinhAsync(cancellationToken);
        banSao.TrangThai = TrangThaiBanSao.DangGiu;
        datTruoc.TrangThai = TrangThaiDatTruoc.DangGiuSach;
        datTruoc.MaBanSaoGiu = banSao.MaBanSao;
        datTruoc.HanGiu = clock.UtcNow.AddDays(quyDinh.SoNgayGiuDatTruoc);

        // Bạn đọc không có tài khoản thì không tạo thông báo (SPEC mục 4).
        if (datTruoc.BanDoc.MaNguoiDung is not null)
        {
            var tenSach = await db.DauSachs.Where(d => d.MaDauSach == banSao.MaDauSach)
                .Select(d => d.TenSach).FirstAsync(cancellationToken);
            notifications.Them(
                datTruoc.BanDoc.MaNguoiDung,
                "Sách đặt trước đã sẵn sàng",
                $"Sách \"{tenSach}\" bạn đặt trước đã có và được giữ cho bạn đến hết ngày "
                + $"{clock.Today.AddDays(quyDinh.SoNgayGiuDatTruoc):dd/MM/yyyy}. Vui lòng đến thư viện nhận sách.");
        }

        return true;
    }

    private async Task GiaiPhongBanSaoGiuAsync(DatTruoc datTruoc, CancellationToken cancellationToken)
    {
        if (datTruoc.BanSaoGiu is { TrangThai: TrangThaiBanSao.DangGiu } banSao)
            await XuLyBanSaoDuocTraAsync(banSao, cancellationToken);
    }

    private Task<PagedResult<DatTruocDto>> TrangAsync(IQueryable<DatTruoc> datTruocs, PagingQuery query, CancellationToken cancellationToken)
        => PagedResult<DatTruocDto>.CreateAsync(
            datTruocs.OrderByDescending(d => d.NgayDat).ThenByDescending(d => d.MaDatTruoc)
                .Select(ReservationMappings.DatTruocExpr(db.DatTruocs)),
            query, cancellationToken);

    private async Task<int> BanDocHienTaiAsync(CancellationToken cancellationToken)
    {
        var maNguoiDung = currentUser.UserId ?? throw new ForbiddenException("Cần đăng nhập để sử dụng chức năng đặt trước.");
        return await db.BanDocs.AsNoTracking()
                   .Where(b => b.MaNguoiDung == maNguoiDung)
                   .Select(b => (int?)b.MaBanDoc)
                   .FirstOrDefaultAsync(cancellationToken)
               ?? throw new NotFoundException("Tài khoản chưa liên kết với hồ sơ bạn đọc.");
    }
}
