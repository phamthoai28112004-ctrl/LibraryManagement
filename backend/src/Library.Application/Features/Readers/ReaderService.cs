using System.Text.Json;
using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Application.Features.Admin;
using Library.Application.Features.Readers.Dtos;
using Library.Domain.Entities;
using Library.Domain.Enums;
using Library.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Library.Application.Features.Readers;

public class ReaderService(
    IAppDbContext db,
    ICauHinhService cauHinh,
    ICurrentUser currentUser,
    IClock clock) : IReaderService
{
    // ---------------- Bạn đọc ----------------

    public async Task<PagedResult<ReaderListItemDto>> ListAsync(ReaderListQuery query, CancellationToken cancellationToken = default)
    {
        var readers = db.BanDocs.AsNoTracking();

        if (query.Keyword.ChuanHoaTuKhoa() is { } keyword)
            readers = readers.Where(x => x.HoTen.Contains(keyword)
                                         || x.SoGiayTo.Contains(keyword)
                                         || x.TheThuViens.Any(t => t.SoThe.Contains(keyword)));

        if (query.LoaiBanDoc is { } loai) readers = readers.Where(x => x.LoaiBanDoc == loai);

        return await PagedResult<ReaderListItemDto>.CreateAsync(
            readers.OrderBy(x => x.HoTen).ThenBy(x => x.MaBanDoc).Select(ReaderMappings.ListItemExpr),
            query, cancellationToken);
    }

    public async Task<ReaderDetailDto> GetAsync(int maBanDoc, CancellationToken cancellationToken = default)
    {
        var header = await db.BanDocs.AsNoTracking()
            .Where(x => x.MaBanDoc == maBanDoc)
            .Select(x => new
            {
                x.MaBanDoc, x.HoTen, x.NgaySinh, x.GioiTinh, x.LoaiBanDoc, x.SoGiayTo, x.Email, x.SoDienThoai, x.DiaChi, x.NgayTao,
                CoTaiKhoan = x.MaNguoiDung != null,
                The = x.TheThuViens.Where(t => t.TrangThai != TrangThaiThe.DaThayThe)
                    .Select(t => new TheThuVienDto(t.MaThe, t.MaBanDoc, t.SoThe, t.NgayCap, t.NgayHetHan, t.TrangThai, t.LyDoKhoa))
                    .FirstOrDefault(),
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy bạn đọc.");

        // Số truy vấn cố định (3), không phụ thuộc số sách/phí.
        var dangMuon = await db.ChiTietPhieuMuons.AsNoTracking()
            .Where(c => c.PhieuMuon.TheThuVien.MaBanDoc == maBanDoc
                        && (c.TrangThai == TrangThaiChiTietMuon.DangMuon || c.TrangThai == TrangThaiChiTietMuon.QuaHan))
            .OrderBy(c => c.HanTra).ThenBy(c => c.MaChiTiet)
            .Select(c => new SachDangMuonDto(c.MaChiTiet, c.BanSao.MaCaBiet, c.BanSao.DauSach.TenSach, c.HanTra, c.TrangThai))
            .ToListAsync(cancellationToken);

        var phi = await db.KhoanPhis.AsNoTracking()
            .Where(f => f.MaBanDoc == maBanDoc && f.TrangThai == TrangThaiPhi.ChuaThanhToan)
            .OrderBy(f => f.NgayLap).ThenBy(f => f.MaKhoanPhi)
            .Select(f => new PhiChuaTraDto(f.MaKhoanPhi, f.LoaiPhi, f.SoTien, f.NgayLap))
            .ToListAsync(cancellationToken);

        return new ReaderDetailDto(
            header.MaBanDoc, header.HoTen, header.NgaySinh, header.GioiTinh, header.LoaiBanDoc, header.SoGiayTo,
            header.Email, header.SoDienThoai, header.DiaChi, header.NgayTao, header.CoTaiKhoan, header.The,
            dangMuon, phi, phi.Sum(f => f.SoTien));
    }

    public async Task<ReaderDetailDto> CreateAsync(LuuBanDocRequest request, CancellationToken cancellationToken = default)
    {
        await KiemTraTrungGiayToAsync(request.SoGiayTo.Trim(), null, cancellationToken);

        var banDoc = new BanDoc { NgayTao = clock.UtcNow };
        Gan(banDoc, request);
        db.BanDocs.Add(banDoc);
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(banDoc.MaBanDoc, cancellationToken);
    }

    public async Task<ReaderDetailDto> UpdateAsync(int maBanDoc, LuuBanDocRequest request, CancellationToken cancellationToken = default)
    {
        var banDoc = await db.BanDocs.FirstOrDefaultAsync(x => x.MaBanDoc == maBanDoc, cancellationToken)
                     ?? throw new NotFoundException("Không tìm thấy bạn đọc.");
        await KiemTraTrungGiayToAsync(request.SoGiayTo.Trim(), maBanDoc, cancellationToken);

        Gan(banDoc, request);
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(maBanDoc, cancellationToken);
    }

    // ---------------- Thẻ ----------------

    public async Task<TheThuVienDto> IssueCardAsync(int maBanDoc, CancellationToken cancellationToken = default)
    {
        if (!await db.BanDocs.AnyAsync(x => x.MaBanDoc == maBanDoc, cancellationToken))
            throw new NotFoundException("Không tìm thấy bạn đọc.");

        var quyDinh = await cauHinh.LayQuyDinhAsync(cancellationToken);
        var homNay = clock.Today;

        await using var tx = await db.BeginTransactionAsync(cancellationToken);

        // Unique index có lọc (MaBanDoc, TrangThai <> DaThayThe): phải lưu việc thay thế thẻ cũ trước khi thêm thẻ mới.
        var theCu = await db.TheThuViens
            .Where(t => t.MaBanDoc == maBanDoc && t.TrangThai != TrangThaiThe.DaThayThe)
            .ToListAsync(cancellationToken);
        foreach (var t in theCu) t.TrangThai = TrangThaiThe.DaThayThe;
        if (theCu.Count > 0) await db.SaveChangesAsync(cancellationToken);

        var the = new TheThuVien
        {
            MaBanDoc = maBanDoc,
            SoThe = await SinhSoTheAsync(homNay.Year, cancellationToken),
            NgayCap = homNay,
            NgayHetHan = homNay.AddMonths(quyDinh.SoThangHieuLucThe),
            TrangThai = TrangThaiThe.HoatDong,
        };
        db.TheThuViens.Add(the);
        GhiNhatKy("CapThe", the.SoThe, new { maBanDoc, theCu = theCu.Select(t => t.SoThe) });
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return the.ToDto();
    }

    public async Task<TheThuVienDto> RenewCardAsync(int maThe, CancellationToken cancellationToken = default)
    {
        var the = await TimTheAsync(maThe, cancellationToken);
        if (the.TrangThai == TrangThaiThe.DaThayThe)
            throw new BusinessRuleException("Thẻ đã bị thay thế bằng thẻ mới, không thể gia hạn.");
        if (the.TrangThai == TrangThaiThe.BiKhoa)
            throw new BusinessRuleException("Thẻ đang bị khóa. Hãy mở khóa trước khi gia hạn.");

        var quyDinh = await cauHinh.LayQuyDinhAsync(cancellationToken);
        var cu = the.NgayHetHan;
        var goc = cu > clock.Today ? cu : clock.Today; // thẻ đã hết hạn thì tính từ hôm nay
        the.NgayHetHan = goc.AddMonths(quyDinh.SoThangHieuLucThe);

        GhiNhatKy("GiaHanThe", the.SoThe, new { cu, moi = the.NgayHetHan });
        await db.SaveChangesAsync(cancellationToken);
        return the.ToDto();
    }

    public async Task<TheThuVienDto> LockCardAsync(int maThe, KhoaTheRequest request, CancellationToken cancellationToken = default)
    {
        var lyDo = request.LyDo.Trim();
        if (lyDo.Length == 0) throw new BusinessRuleException("Phải nhập lý do khóa thẻ.");

        var the = await TimTheAsync(maThe, cancellationToken);
        if (the.TrangThai != TrangThaiThe.HoatDong)
            throw new BusinessRuleException(the.TrangThai == TrangThaiThe.BiKhoa
                ? "Thẻ đã bị khóa."
                : "Thẻ đã bị thay thế, không thể khóa.");

        the.TrangThai = TrangThaiThe.BiKhoa;
        the.LyDoKhoa = lyDo;
        GhiNhatKy("KhoaThe", the.SoThe, new { lyDo });
        await db.SaveChangesAsync(cancellationToken);
        return the.ToDto();
    }

    public async Task<TheThuVienDto> UnlockCardAsync(int maThe, CancellationToken cancellationToken = default)
    {
        var the = await TimTheAsync(maThe, cancellationToken);
        if (the.TrangThai != TrangThaiThe.BiKhoa)
            throw new BusinessRuleException("Thẻ không ở trạng thái bị khóa.");

        var lyDoCu = the.LyDoKhoa;
        the.TrangThai = TrangThaiThe.HoatDong;
        the.LyDoKhoa = null;
        GhiNhatKy("MoKhoaThe", the.SoThe, new { lyDoCu });
        await db.SaveChangesAsync(cancellationToken);
        return the.ToDto();
    }

    // ---------------- Hỗ trợ ----------------

    private async Task<TheThuVien> TimTheAsync(int maThe, CancellationToken cancellationToken)
        => await db.TheThuViens.FirstOrDefaultAsync(x => x.MaThe == maThe, cancellationToken)
           ?? throw new NotFoundException("Không tìm thấy thẻ thư viện.");

    private async Task KiemTraTrungGiayToAsync(string soGiayTo, int? boQuaId, CancellationToken cancellationToken)
    {
        if (await db.BanDocs.AnyAsync(x => x.SoGiayTo == soGiayTo && x.MaBanDoc != boQuaId, cancellationToken))
            throw new ConflictException("Số giấy tờ đã được đăng ký cho một bạn đọc khác.");
    }

    /// <summary>Đọc số lớn nhất trong năm bên trong giao tác; request đồng thời sinh trùng sẽ bị unique index SoThe chặn (→ 409).</summary>
    private async Task<string> SinhSoTheAsync(int nam, CancellationToken cancellationToken)
    {
        var prefix = ReaderCodes.PrefixNam(nam);
        var lonNhat = await db.TheThuViens
            .Where(t => t.SoThe.StartsWith(prefix) && t.SoThe.Length == ReaderCodes.Length)
            .OrderByDescending(t => t.SoThe)
            .Select(t => t.SoThe)
            .FirstOrDefaultAsync(cancellationToken);

        var so = ReaderCodes.SoLonNhat(lonNhat, nam) + 1;
        if (so > ReaderCodes.MaxSo) throw new BusinessRuleException($"Đã hết dải số thẻ của năm {nam}.");
        return ReaderCodes.Format(nam, so);
    }

    private void GhiNhatKy(string hanhDong, string maDoiTuong, object chiTiet)
        => db.NhatKys.Add(new NhatKy
        {
            MaNguoiDung = currentUser.UserId,
            HanhDong = hanhDong,
            DoiTuong = "TheThuVien",
            MaDoiTuong = maDoiTuong,
            ThoiGian = clock.UtcNow,
            ChiTiet = JsonSerializer.Serialize(chiTiet),
        });

    private static void Gan(BanDoc banDoc, LuuBanDocRequest r)
    {
        banDoc.HoTen = r.HoTen.Trim();
        banDoc.NgaySinh = r.NgaySinh;
        banDoc.GioiTinh = r.GioiTinh;
        banDoc.LoaiBanDoc = r.LoaiBanDoc;
        banDoc.SoGiayTo = r.SoGiayTo.Trim();
        banDoc.Email = r.Email.Gon();
        banDoc.SoDienThoai = r.SoDienThoai.Gon();
        banDoc.DiaChi = r.DiaChi.Gon();
    }
}
