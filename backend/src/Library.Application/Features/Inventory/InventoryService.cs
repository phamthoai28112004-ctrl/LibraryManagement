using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Application.Features.Inventory.Dtos;
using Library.Application.Features.Notifications;
using Library.Domain.Entities;
using Library.Domain.Enums;
using Library.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Library.Application.Features.Inventory;

public class InventoryService(
    IAppDbContext db,
    ICurrentUser currentUser,
    IClock clock,
    INotificationService notifications) : IInventoryService
{
    public Task<PagedResult<DotKiemKeDto>> ListAsync(PagingQuery query, CancellationToken cancellationToken = default)
        => PagedResult<DotKiemKeDto>.CreateAsync(
            db.DotKiemKes.AsNoTracking()
                .OrderByDescending(d => d.NgayBatDau).ThenByDescending(d => d.MaDotKiemKe)
                .Select(InventoryMappings.DotExpr),
            query, cancellationToken);

    public async Task<DotKiemKeDto> CreateAsync(TaoDotKiemKeRequest request, CancellationToken cancellationToken = default)
    {
        var nguoiTao = currentUser.UserId ?? throw new ForbiddenException("Cần đăng nhập để tạo đợt kiểm kê.");
        var phamVi = request.PhamVi.Gon();

        var banSaos = db.BanSaos.AsNoTracking()
            .Where(b => b.TrangThai == TrangThaiBanSao.SanSang || b.TrangThai == TrangThaiBanSao.DangGiu);
        if (phamVi is not null) banSaos = banSaos.Where(b => b.ViTriKe != null && b.ViTriKe.StartsWith(phamVi));
        var danhSach = await banSaos.Select(b => new { b.MaBanSao, b.TrangThai }).ToListAsync(cancellationToken);

        var dot = new DotKiemKe
        {
            TenDot = request.TenDot.Trim(),
            PhamVi = phamVi,
            NgayBatDau = clock.UtcNow,
            TrangThai = TrangThaiKiemKe.DangThucHien,
            MaNguoiTao = nguoiTao,
        };
        foreach (var b in danhSach)
            dot.ChiTiets.Add(new ChiTietKiemKe { MaBanSao = b.MaBanSao, TrangThaiHeThong = b.TrangThai });

        db.DotKiemKes.Add(dot);
        await db.SaveChangesAsync(cancellationToken);
        return await DocDotAsync(dot.MaDotKiemKe, cancellationToken);
    }

    public async Task<DotKiemKeChiTietDto> GetAsync(int maDotKiemKe, PagingQuery query, CancellationToken cancellationToken = default)
    {
        var dot = await DocDotAsync(maDotKiemKe, cancellationToken);
        var chiTiets = await PagedResult<ChiTietKiemKeDto>.CreateAsync(
            db.ChiTietKiemKes.AsNoTracking()
                .Where(c => c.MaDotKiemKe == maDotKiemKe)
                .OrderByDescending(c => c.ThoiGianQuet)
                .ThenBy(c => c.BanSao.ViTriKe)
                .ThenBy(c => c.BanSao.MaCaBiet)
                .Select(InventoryMappings.ChiTietExpr),
            query, cancellationToken);
        return new DotKiemKeChiTietDto(dot, chiTiets);
    }

    public async Task<KetQuaQuetKiemKeDto> ScanAsync(int maDotKiemKe, QuetKiemKeRequest request, CancellationToken cancellationToken = default)
    {
        var trangThaiDot = await db.DotKiemKes.AsNoTracking()
                               .Where(d => d.MaDotKiemKe == maDotKiemKe)
                               .Select(d => (TrangThaiKiemKe?)d.TrangThai)
                               .FirstOrDefaultAsync(cancellationToken)
                           ?? throw new NotFoundException("Không tìm thấy đợt kiểm kê.");
        if (trangThaiDot != TrangThaiKiemKe.DangThucHien)
            throw new BusinessRuleException("Đợt kiểm kê đã hoàn tất, không thể quét thêm.");

        var maCaBiet = request.MaCaBiet.Trim();
        var banSao = await db.BanSaos.AsNoTracking()
                         .Where(b => b.MaCaBiet == maCaBiet)
                         .Select(b => new { b.MaBanSao, b.TrangThai })
                         .FirstOrDefaultAsync(cancellationToken)
                     ?? throw new NotFoundException($"Không tìm thấy bản sao có mã {maCaBiet}.");

        var chiTiet = await db.ChiTietKiemKes.FirstOrDefaultAsync(
            c => c.MaDotKiemKe == maDotKiemKe && c.MaBanSao == banSao.MaBanSao, cancellationToken);

        if (chiTiet is null)
        {
            chiTiet = new ChiTietKiemKe
            {
                MaDotKiemKe = maDotKiemKe,
                MaBanSao = banSao.MaBanSao,
                TrangThaiHeThong = banSao.TrangThai,
                KetQua = KetQuaKiemKe.Thua,
            };
            db.ChiTietKiemKes.Add(chiTiet);
        }
        else if (chiTiet.KetQua != KetQuaKiemKe.Thua)
        {
            chiTiet.KetQua = request.KetQua ?? KetQuaKiemKe.CoMat;
        }

        chiTiet.ThoiGianQuet = clock.UtcNow;
        chiTiet.GhiChu = request.GhiChu.Gon() ?? chiTiet.GhiChu;
        await db.SaveChangesAsync(cancellationToken);

        var dto = await db.ChiTietKiemKes.AsNoTracking()
            .Where(c => c.MaDotKiemKe == maDotKiemKe && c.MaBanSao == banSao.MaBanSao)
            .Select(InventoryMappings.ChiTietExpr)
            .FirstAsync(cancellationToken);
        return new KetQuaQuetKiemKeDto(dto, await DocDotAsync(maDotKiemKe, cancellationToken));
    }

    public async Task<KetQuaHoanTatKiemKeDto> CompleteAsync(int maDotKiemKe, HoanTatKiemKeRequest request, CancellationToken cancellationToken = default)
    {
        await using var tx = await db.BeginTransactionAsync(cancellationToken);

        var dot = await db.DotKiemKes.FirstOrDefaultAsync(d => d.MaDotKiemKe == maDotKiemKe, cancellationToken)
                  ?? throw new NotFoundException("Không tìm thấy đợt kiểm kê.");
        if (dot.TrangThai != TrangThaiKiemKe.DangThucHien)
            throw new BusinessRuleException("Đợt kiểm kê đã hoàn tất trước đó.");

        var chiTiets = await db.ChiTietKiemKes
            .Include(c => c.BanSao).ThenInclude(b => b.DauSach)
            .Where(c => c.MaDotKiemKe == maDotKiemKe && (c.KetQua == null || c.KetQua == KetQuaKiemKe.HuHong))
            .ToListAsync(cancellationToken);

        foreach (var c in chiTiets.Where(c => c.KetQua is null)) c.KetQua = KetQuaKiemKe.Thieu;

        dot.TrangThai = TrangThaiKiemKe.DaHoanTat;
        dot.NgayKetThuc = clock.UtcNow;

        int soMat = 0, soHuHong = 0, soBoQua = 0, soThuHoi = 0;
        if (request.ApDungThayDoi)
        {
            var dangGiu = new List<BanSao>();
            foreach (var c in chiTiets)
            {
                // Bản sao đã được mượn hoặc đổi trạng thái sau khi tạo đợt thì kết quả kiểm kê không còn phản ánh đúng.
                if (c.BanSao.TrangThai is not (TrangThaiBanSao.SanSang or TrangThaiBanSao.DangGiu))
                {
                    soBoQua++;
                    continue;
                }

                if (c.BanSao.TrangThai == TrangThaiBanSao.DangGiu) dangGiu.Add(c.BanSao);

                if (c.KetQua == KetQuaKiemKe.Thieu)
                {
                    c.BanSao.TrangThai = TrangThaiBanSao.Mat;
                    soMat++;
                }
                else
                {
                    c.BanSao.TrangThai = TrangThaiBanSao.HuHong;
                    soHuHong++;
                }
            }

            soThuHoi = await ThuHoiLuotGiuAsync(dangGiu, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return new KetQuaHoanTatKiemKeDto(
            await DocDotAsync(maDotKiemKe, cancellationToken), request.ApDungThayDoi, soMat, soHuHong, soBoQua, soThuHoi);
    }

    /// <summary>Bản sao đang giữ không còn dùng được: đặt trước quay lại hàng chờ (giữ NgayDat), yêu cầu mượn bị hủy.</summary>
    private async Task<int> ThuHoiLuotGiuAsync(List<BanSao> banSaos, CancellationToken cancellationToken)
    {
        if (banSaos.Count == 0) return 0;

        var tenSach = banSaos.ToDictionary(b => b.MaBanSao, b => b.DauSach.TenSach);
        var ids = tenSach.Keys.ToList();

        var datTruocs = await db.DatTruocs
            .Include(d => d.BanDoc)
            .Where(d => d.TrangThai == TrangThaiDatTruoc.DangGiuSach && d.MaBanSaoGiu != null && ids.Contains(d.MaBanSaoGiu.Value))
            .ToListAsync(cancellationToken);
        foreach (var d in datTruocs)
        {
            notifications.Them(
                d.BanDoc.MaNguoiDung,
                "Sách đặt trước tạm thời chưa có",
                $"Bản sách \"{tenSach[d.MaBanSaoGiu!.Value]}\" đang giữ cho bạn không còn sử dụng được sau kiểm kê. "
                + "Đặt trước của bạn được giữ nguyên vị trí trong hàng chờ.");
            d.TrangThai = TrangThaiDatTruoc.DangCho;
            d.MaBanSaoGiu = null;
            d.HanGiu = null;
        }

        var yeuCaus = await db.YeuCauMuons
            .Include(y => y.BanDoc)
            .Where(y => y.TrangThai == TrangThaiYeuCauMuon.ChoNhan && ids.Contains(y.MaBanSao))
            .ToListAsync(cancellationToken);
        foreach (var y in yeuCaus)
        {
            notifications.Them(
                y.BanDoc.MaNguoiDung,
                "Yêu cầu mượn đã bị hủy",
                $"Bản sách \"{tenSach[y.MaBanSao]}\" trong yêu cầu mượn của bạn không còn sử dụng được sau kiểm kê nên yêu cầu đã bị hủy.");
            y.TrangThai = TrangThaiYeuCauMuon.DaHuy;
        }

        return datTruocs.Count + yeuCaus.Count;
    }

    private async Task<DotKiemKeDto> DocDotAsync(int maDotKiemKe, CancellationToken cancellationToken)
        => await db.DotKiemKes.AsNoTracking()
               .Where(d => d.MaDotKiemKe == maDotKiemKe)
               .Select(InventoryMappings.DotExpr)
               .FirstOrDefaultAsync(cancellationToken)
           ?? throw new NotFoundException("Không tìm thấy đợt kiểm kê.");
}
