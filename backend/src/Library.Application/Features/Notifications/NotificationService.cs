using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Application.Features.Notifications.Dtos;
using Library.Domain.Entities;
using Library.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Library.Application.Features.Notifications;

public class NotificationService(IAppDbContext db, ICurrentUser currentUser, IClock clock) : INotificationService
{
    public void Them(int? maNguoiDung, string tieuDe, string noiDung)
    {
        if (maNguoiDung is null) return;
        db.ThongBaos.Add(new ThongBao
        {
            MaNguoiDung = maNguoiDung.Value,
            TieuDe = tieuDe,
            NoiDung = noiDung,
            NgayTao = clock.UtcNow,
        });
    }

    public async Task<DanhSachThongBaoDto> ListMineAsync(PagingQuery query, CancellationToken cancellationToken = default)
    {
        var maNguoiDung = NguoiDungHienTai();
        var cuaToi = db.ThongBaos.AsNoTracking().Where(t => t.MaNguoiDung == maNguoiDung);

        var trang = await PagedResult<ThongBaoDto>.CreateAsync(
            cuaToi.OrderByDescending(t => t.NgayTao).ThenByDescending(t => t.MaThongBao)
                .Select(t => new ThongBaoDto(t.MaThongBao, t.TieuDe, t.NoiDung, t.DaDoc, t.NgayTao)),
            query, cancellationToken);

        return new DanhSachThongBaoDto
        {
            Items = trang.Items,
            Page = trang.Page,
            PageSize = trang.PageSize,
            TotalItems = trang.TotalItems,
            SoChuaDoc = await cuaToi.CountAsync(t => !t.DaDoc, cancellationToken),
        };
    }

    public async Task MarkReadAsync(int maThongBao, CancellationToken cancellationToken = default)
    {
        var maNguoiDung = NguoiDungHienTai();
        var thongBao = await db.ThongBaos.FirstOrDefaultAsync(t => t.MaThongBao == maThongBao, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy thông báo.");
        if (thongBao.MaNguoiDung != maNguoiDung)
            throw new ForbiddenException("Bạn chỉ được thao tác trên thông báo của chính mình.");

        thongBao.DaDoc = true;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkAllReadAsync(CancellationToken cancellationToken = default)
    {
        var maNguoiDung = NguoiDungHienTai();
        await db.ThongBaos
            .Where(t => t.MaNguoiDung == maNguoiDung && !t.DaDoc)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.DaDoc, true), cancellationToken);
    }

    private int NguoiDungHienTai()
        => currentUser.UserId ?? throw new ForbiddenException("Cần đăng nhập để xem thông báo.");
}
