using Library.Application.Abstractions;
using Library.Application.Features.Admin;
using Library.Domain.Entities;
using Library.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Library.Application.Features.Reservations;

public class ReservationService(IAppDbContext db, ICauHinhService cauHinh, IClock clock) : IReservationService
{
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
        if (datTruoc.BanDoc.MaNguoiDung is { } maNguoiDung)
        {
            var tenSach = await db.DauSachs.Where(d => d.MaDauSach == banSao.MaDauSach)
                .Select(d => d.TenSach).FirstAsync(cancellationToken);
            db.ThongBaos.Add(new ThongBao
            {
                MaNguoiDung = maNguoiDung,
                TieuDe = "Sách đặt trước đã sẵn sàng",
                NoiDung = $"Sách \"{tenSach}\" bạn đặt trước đã có và được giữ cho bạn đến hết ngày "
                          + $"{clock.Today.AddDays(quyDinh.SoNgayGiuDatTruoc):dd/MM/yyyy}. Vui lòng đến thư viện nhận sách.",
                NgayTao = clock.UtcNow,
            });
        }

        return true;
    }
}
