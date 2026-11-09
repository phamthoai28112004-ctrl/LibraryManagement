using System.Text.Json;
using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Application.Features.Admin;
using Library.Application.Features.Fees.Dtos;
using Library.Domain.Entities;
using Library.Domain.Enums;
using Library.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Library.Application.Features.Fees;

public class FeeService(IAppDbContext db, ICurrentUser currentUser, IClock clock) : IFeeService
{
    public int TinhSoNgayTre(DateOnly hanTra, DateOnly ngayTra)
        => Math.Max(0, ngayTra.DayNumber - hanTra.DayNumber);

    public decimal TinhPhiTreHan(DateOnly hanTra, DateOnly ngayTra, decimal giaBia, QuyDinh quyDinh)
        => Math.Min(TinhSoNgayTre(hanTra, ngayTra) * quyDinh.PhiTreHanMoiNgay, giaBia);

    public async Task<PagedResult<KhoanPhiDto>> ListAsync(FeeListQuery query, CancellationToken cancellationToken = default)
    {
        var fees = db.KhoanPhis.AsNoTracking();
        if (query.TrangThai is { } trangThai) fees = fees.Where(f => f.TrangThai == trangThai);
        if (query.MaBanDoc is { } maBanDoc) fees = fees.Where(f => f.MaBanDoc == maBanDoc);
        if (query.LoaiPhi is { } loai) fees = fees.Where(f => f.LoaiPhi == loai);

        return await PagedResult<KhoanPhiDto>.CreateAsync(
            fees.OrderByDescending(f => f.NgayLap).ThenByDescending(f => f.MaKhoanPhi).Select(FeeMappings.DtoExpr),
            query, cancellationToken);
    }

    public Task<PagedResult<KhoanPhiDto>> ListMineAsync(PagingQuery query, CancellationToken cancellationToken = default)
    {
        var maNguoiDung = currentUser.UserId ?? throw new ForbiddenException("Cần đăng nhập để xem khoản phí.");

        return PagedResult<KhoanPhiDto>.CreateAsync(
            db.KhoanPhis.AsNoTracking()
                .Where(f => f.BanDoc.MaNguoiDung == maNguoiDung)
                .OrderByDescending(f => f.NgayLap).ThenByDescending(f => f.MaKhoanPhi)
                .Select(FeeMappings.DtoExpr),
            query, cancellationToken);
    }

    public async Task<KhoanPhiDto> PayAsync(int maKhoanPhi, CancellationToken cancellationToken = default)
    {
        var phi = await TimPhiChuaThanhToanAsync(maKhoanPhi, "thu", cancellationToken);

        phi.TrangThai = TrangThaiPhi.DaThanhToan;
        phi.NgayThanhToan = clock.UtcNow;
        phi.MaThuThuThu = currentUser.UserId;
        GhiNhatKy("ThuPhi", phi, new { phi.MaBanDoc, phi.LoaiPhi, phi.SoTien });
        await db.SaveChangesAsync(cancellationToken);
        return await DocAsync(maKhoanPhi, cancellationToken);
    }

    public async Task<KhoanPhiDto> WaiveAsync(int maKhoanPhi, MienPhiRequest request, CancellationToken cancellationToken = default)
    {
        var lyDo = request.LyDo.Trim();
        if (lyDo.Length == 0) throw new BusinessRuleException("Phải nhập lý do miễn phí.");

        var phi = await TimPhiChuaThanhToanAsync(maKhoanPhi, "miễn", cancellationToken);

        phi.TrangThai = TrangThaiPhi.Mien;
        phi.MaThuThuThu = currentUser.UserId;
        phi.GhiChu = $"Miễn phí: {lyDo}";
        GhiNhatKy("MienPhi", phi, new { phi.MaBanDoc, phi.LoaiPhi, phi.SoTien, lyDo });
        await db.SaveChangesAsync(cancellationToken);
        return await DocAsync(maKhoanPhi, cancellationToken);
    }

    private async Task<KhoanPhi> TimPhiChuaThanhToanAsync(int maKhoanPhi, string hanhDong, CancellationToken cancellationToken)
    {
        var phi = await db.KhoanPhis.FirstOrDefaultAsync(f => f.MaKhoanPhi == maKhoanPhi, cancellationToken)
                  ?? throw new NotFoundException("Không tìm thấy khoản phí.");
        if (phi.TrangThai != TrangThaiPhi.ChuaThanhToan)
            throw new BusinessRuleException($"Khoản phí không ở trạng thái chưa thanh toán nên không thể {hanhDong}.");
        return phi;
    }

    private Task<KhoanPhiDto> DocAsync(int maKhoanPhi, CancellationToken cancellationToken)
        => db.KhoanPhis.AsNoTracking().Where(f => f.MaKhoanPhi == maKhoanPhi).Select(FeeMappings.DtoExpr).FirstAsync(cancellationToken);

    private void GhiNhatKy(string hanhDong, KhoanPhi phi, object chiTiet)
        => db.NhatKys.Add(new NhatKy
        {
            MaNguoiDung = currentUser.UserId,
            HanhDong = hanhDong,
            DoiTuong = "KhoanPhi",
            MaDoiTuong = phi.MaKhoanPhi.ToString(),
            ThoiGian = clock.UtcNow,
            ChiTiet = JsonSerializer.Serialize(chiTiet),
        });
}
