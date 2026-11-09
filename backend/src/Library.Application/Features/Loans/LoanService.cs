using System.Text.Json;
using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Application.Features.Admin;
using Library.Application.Features.Fees;
using Library.Application.Features.Loans.Dtos;
using Library.Application.Features.Readers;
using Library.Application.Features.Reservations;
using Library.Domain.Entities;
using Library.Domain.Enums;
using Library.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Library.Application.Features.Loans;

public class LoanService(
    IAppDbContext db,
    ICauHinhService cauHinh,
    ICurrentUser currentUser,
    IClock clock,
    IFeeService feeService,
    IReservationService reservationService) : ILoanService
{
    // ---------------- Điều kiện cho mượn (QD08) ----------------

    public async Task<EligibilityDto> CheckEligibilityAsync(string soThe, CancellationToken cancellationToken = default)
    {
        var the = await TimTheAsync(soThe, asNoTracking: true, cancellationToken);
        var quyDinh = await cauHinh.LayQuyDinhAsync(cancellationToken);
        var danhGia = await DanhGiaDieuKienAsync(the, quyDinh, cancellationToken);

        var giuTheoDatTruoc = await db.DatTruocs.AsNoTracking()
            .Where(d => d.MaBanDoc == the.MaBanDoc && d.TrangThai == TrangThaiDatTruoc.DangGiuSach && d.MaBanSaoGiu != null)
            .Select(d => new BanSaoDangGiuDto(d.MaBanSaoGiu!.Value, d.BanSaoGiu!.MaCaBiet, d.MaDauSach, d.DauSach.TenSach, d.HanGiu))
            .ToListAsync(cancellationToken);
        var giuTheoYeuCau = await db.YeuCauMuons.AsNoTracking()
            .Where(y => y.MaBanDoc == the.MaBanDoc && y.TrangThai == TrangThaiYeuCauMuon.ChoNhan)
            .Select(y => new BanSaoDangGiuDto(y.MaBanSao, y.BanSao.MaCaBiet, y.BanSao.MaDauSach, y.BanSao.DauSach.TenSach, y.HanNhan))
            .ToListAsync(cancellationToken);

        var banDoc = the.BanDoc;
        return new EligibilityDto(
            danhGia.LyDo.Count == 0,
            danhGia.LyDo,
            new BanDocTomTatDto(banDoc.MaBanDoc, banDoc.HoTen, banDoc.LoaiBanDoc, banDoc.SoGiayTo),
            the.ToDto(),
            danhGia.SoDangMuon,
            Math.Max(0, quyDinh.SoCuonToiDa - danhGia.SoDangMuon),
            giuTheoDatTruoc.Concat(giuTheoYeuCau).OrderBy(x => x.MaCaBiet).ToList(),
            clock.Today.AddDays(quyDinh.SoNgayMuon));
    }

    public async Task<DanhGiaDieuKien> DanhGiaDieuKienAsync(TheThuVien the, QuyDinh quyDinh, CancellationToken cancellationToken = default)
    {
        var homNay = clock.Today;
        var lyDo = new List<string>();

        switch (the.TrangThai)
        {
            case TrangThaiThe.BiKhoa:
                lyDo.Add(string.IsNullOrWhiteSpace(the.LyDoKhoa) ? "Thẻ đang bị khóa." : $"Thẻ đang bị khóa: {the.LyDoKhoa}.");
                break;
            case TrangThaiThe.DaThayThe:
                lyDo.Add("Thẻ đã bị thay thế bằng thẻ mới.");
                break;
        }
        if (the.NgayHetHan < homNay) lyDo.Add($"Thẻ đã hết hạn ngày {the.NgayHetHan:dd/MM/yyyy}.");

        var dangMuon = db.ChiTietPhieuMuons.AsNoTracking()
            .Where(c => c.PhieuMuon.TheThuVien.MaBanDoc == the.MaBanDoc
                        && (c.TrangThai == TrangThaiChiTietMuon.DangMuon || c.TrangThai == TrangThaiChiTietMuon.QuaHan));
        var soDangMuon = await dangMuon.CountAsync(cancellationToken);
        var soQuaHan = await dangMuon.CountAsync(
            c => c.TrangThai == TrangThaiChiTietMuon.QuaHan || c.HanTra < homNay, cancellationToken);
        if (soQuaHan > 0) lyDo.Add($"Đang có {soQuaHan} cuốn quá hạn chưa trả.");

        var noPhi = await db.KhoanPhis.AsNoTracking()
            .Where(f => f.MaBanDoc == the.MaBanDoc && f.TrangThai == TrangThaiPhi.ChuaThanhToan)
            .SumAsync(f => (decimal?)f.SoTien, cancellationToken) ?? 0;
        if (noPhi > 0) lyDo.Add($"Còn nợ phí chưa thanh toán: {DinhDangTien(noPhi)}.");

        if (soDangMuon >= quyDinh.SoCuonToiDa) lyDo.Add($"Đã mượn đủ {quyDinh.SoCuonToiDa} cuốn, chưa thể mượn thêm.");

        return new DanhGiaDieuKien(lyDo, soDangMuon);
    }

    // ---------------- Lập phiếu mượn ----------------

    public async Task<PhieuMuonDto> CreateLoanAsync(TaoPhieuMuonRequest request, CancellationToken cancellationToken = default)
    {
        var thuThu = currentUser.UserId ?? throw new ForbiddenException("Cần đăng nhập để lập phiếu mượn.");
        var maCaBiets = request.MaCaBiet.Select(m => m.Trim()).Where(m => m.Length > 0).ToList();
        if (maCaBiets.Count == 0) throw new BusinessRuleException("Phải nhập ít nhất một mã cá biệt.");
        if (maCaBiets.Select(m => m.ToUpperInvariant()).Distinct().Count() != maCaBiets.Count)
            throw new BusinessRuleException("Mã cá biệt bị nhập trùng trong cùng một phiếu.");

        var quyDinh = await cauHinh.LayQuyDinhAsync(cancellationToken);
        var homNay = clock.Today;

        await using var tx = await db.BeginTransactionAsync(cancellationToken);

        // Kiểm tra lại toàn bộ điều kiện bên trong giao tác.
        var the = await TimTheAsync(request.SoThe, asNoTracking: false, cancellationToken);
        var danhGia = await DanhGiaDieuKienAsync(the, quyDinh, cancellationToken);
        if (danhGia.LyDo.Count > 0)
            throw new BusinessRuleException("Bạn đọc không đủ điều kiện mượn sách.", danhGia.LyDo);

        var conLai = quyDinh.SoCuonToiDa - danhGia.SoDangMuon;
        if (maCaBiets.Count > conLai)
            throw new BusinessRuleException(
                $"Chỉ được mượn thêm tối đa {conLai} cuốn (đang mượn {danhGia.SoDangMuon}/{quyDinh.SoCuonToiDa}).");

        var banSaos = await db.BanSaos.Include(b => b.DauSach)
            .Where(b => maCaBiets.Contains(b.MaCaBiet))
            .ToListAsync(cancellationToken);

        var loi = new List<string>();
        foreach (var ma in maCaBiets)
            if (!banSaos.Any(b => string.Equals(b.MaCaBiet, ma, StringComparison.OrdinalIgnoreCase)))
                loi.Add($"Không tìm thấy bản sao có mã {ma}.");

        var ids = banSaos.Select(b => b.MaBanSao).ToList();
        var datTruocGiu = await db.DatTruocs
            .Where(d => d.MaBanDoc == the.MaBanDoc && d.TrangThai == TrangThaiDatTruoc.DangGiuSach
                        && d.MaBanSaoGiu != null && ids.Contains(d.MaBanSaoGiu.Value))
            .ToListAsync(cancellationToken);
        var yeuCauGiu = await db.YeuCauMuons
            .Where(y => y.MaBanDoc == the.MaBanDoc && y.TrangThai == TrangThaiYeuCauMuon.ChoNhan && ids.Contains(y.MaBanSao))
            .ToListAsync(cancellationToken);

        foreach (var b in banSaos)
        {
            var giuChoMinh = datTruocGiu.Any(d => d.MaBanSaoGiu == b.MaBanSao) || yeuCauGiu.Any(y => y.MaBanSao == b.MaBanSao);
            if (b.TrangThai == TrangThaiBanSao.SanSang) continue;
            if (b.TrangThai == TrangThaiBanSao.DangGiu && giuChoMinh) continue;

            loi.Add(b.TrangThai switch
            {
                TrangThaiBanSao.DangMuon => $"Bản sao {b.MaCaBiet} đang được mượn.",
                TrangThaiBanSao.DangGiu => $"Bản sao {b.MaCaBiet} đang được giữ cho bạn đọc khác.",
                TrangThaiBanSao.HuHong => $"Bản sao {b.MaCaBiet} đang hư hỏng.",
                TrangThaiBanSao.Mat => $"Bản sao {b.MaCaBiet} đã mất.",
                _ => $"Bản sao {b.MaCaBiet} đã thanh lý.",
            });
        }
        if (loi.Count > 0) throw new BusinessRuleException("Không lập được phiếu mượn.", loi);

        var phieu = new PhieuMuon
        {
            MaThe = the.MaThe,
            MaThuThu = thuThu,
            NgayMuon = clock.UtcNow,
            Nguon = NguonPhieuMuon.TaiQuay,
            TrangThai = TrangThaiPhieuMuon.DangMuon,
            GhiChu = request.GhiChu.Gon(),
        };
        var hanTra = homNay.AddDays(quyDinh.SoNgayMuon);
        foreach (var b in banSaos)
        {
            phieu.ChiTiets.Add(new ChiTietPhieuMuon { BanSao = b, HanTra = hanTra, TrangThai = TrangThaiChiTietMuon.DangMuon });
            b.TrangThai = TrangThaiBanSao.DangMuon;
        }

        // Bản sao đang giữ cho chính bạn đọc: đóng DatTruoc / YeuCauMuon tương ứng.
        foreach (var d in datTruocGiu) d.TrangThai = TrangThaiDatTruoc.HoanTat;
        foreach (var y in yeuCauGiu)
        {
            y.TrangThai = TrangThaiYeuCauMuon.DaNhan;
            y.PhieuMuon = phieu;
        }

        db.PhieuMuons.Add(phieu);
        await db.SaveChangesAsync(cancellationToken);

        GhiNhatKy("LapPhieuMuon", "PhieuMuon", phieu.MaPhieuMuon.ToString(), new
        {
            soThe = the.SoThe,
            maBanDoc = the.MaBanDoc,
            hanTra = hanTra.ToString("yyyy-MM-dd"),
            banSao = banSaos.Select(b => b.MaCaBiet),
        });
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return await GetAsync(phieu.MaPhieuMuon, cancellationToken);
    }

    // ---------------- Tra cứu phiếu ----------------

    public async Task<PagedResult<PhieuMuonDto>> ListAsync(LoanListQuery query, CancellationToken cancellationToken = default)
    {
        var homNay = clock.Today;
        var phieus = db.PhieuMuons.AsNoTracking();

        if (query.TrangThai is { } trangThai) phieus = phieus.Where(p => p.TrangThai == trangThai);
        if (query.MaBanDoc is { } maBanDoc) phieus = phieus.Where(p => p.TheThuVien.MaBanDoc == maBanDoc);
        if (query.From is { } from)
        {
            var tu = VnTime.DauNgayUtc(from);
            phieus = phieus.Where(p => p.NgayMuon >= tu);
        }
        if (query.To is { } to)
        {
            var den = VnTime.CuoiNgayUtc(to);
            phieus = phieus.Where(p => p.NgayMuon < den);
        }
        if (query.QuaHan is { } quaHan)
        {
            phieus = quaHan
                ? phieus.Where(p => p.ChiTiets.Any(c => c.TrangThai == TrangThaiChiTietMuon.QuaHan
                                                        || (c.TrangThai == TrangThaiChiTietMuon.DangMuon && c.HanTra < homNay)))
                : phieus.Where(p => !p.ChiTiets.Any(c => c.TrangThai == TrangThaiChiTietMuon.QuaHan
                                                         || (c.TrangThai == TrangThaiChiTietMuon.DangMuon && c.HanTra < homNay)));
        }

        return await PagedResult<PhieuMuonDto>.CreateAsync(
            phieus.OrderByDescending(p => p.NgayMuon).ThenByDescending(p => p.MaPhieuMuon).Select(LoanMappings.PhieuMuonExpr),
            query, cancellationToken);
    }

    public async Task<PhieuMuonDto> GetAsync(int maPhieuMuon, CancellationToken cancellationToken = default)
        => await db.PhieuMuons.AsNoTracking()
               .Where(p => p.MaPhieuMuon == maPhieuMuon)
               .Select(LoanMappings.PhieuMuonExpr)
               .FirstOrDefaultAsync(cancellationToken)
           ?? throw new NotFoundException("Không tìm thấy phiếu mượn.");

    // ---------------- Của bạn đọc đăng nhập ----------------

    public async Task<IReadOnlyList<SachDangMuonDto>> ListMyLoansAsync(CancellationToken cancellationToken = default)
    {
        var maNguoiDung = currentUser.UserId ?? throw new ForbiddenException("Cần đăng nhập để xem sách đang mượn.");
        var quyDinh = await cauHinh.LayQuyDinhAsync(cancellationToken);
        var homNay = clock.Today;

        var dong = await db.ChiTietPhieuMuons.AsNoTracking()
            .Where(c => c.PhieuMuon.TheThuVien.BanDoc.MaNguoiDung == maNguoiDung
                        && (c.TrangThai == TrangThaiChiTietMuon.DangMuon || c.TrangThai == TrangThaiChiTietMuon.QuaHan))
            .OrderBy(c => c.HanTra).ThenBy(c => c.MaChiTiet)
            .Select(c => new
            {
                c.MaChiTiet, c.MaPhieuMuon, c.BanSao.MaCaBiet, c.BanSao.MaDauSach, c.BanSao.DauSach.TenSach, c.BanSao.DauSach.AnhBia,
                c.PhieuMuon.NgayMuon, c.HanTra, c.SoLanGiaHan, c.TrangThai,
                CoNguoiCho = db.DatTruocs.Any(d => d.MaDauSach == c.BanSao.MaDauSach && d.TrangThai == TrangThaiDatTruoc.DangCho),
            })
            .ToListAsync(cancellationToken);

        return dong.Select(x =>
        {
            var lyDo = LyDoKhongGiaHan(x.TrangThai, x.HanTra, x.SoLanGiaHan, x.CoNguoiCho, quyDinh, homNay);
            return new SachDangMuonDto(
                x.MaChiTiet, x.MaPhieuMuon, x.MaCaBiet, x.MaDauSach, x.TenSach, x.AnhBia, x.NgayMuon, x.HanTra, x.SoLanGiaHan, x.TrangThai,
                feeService.TinhSoNgayTre(x.HanTra, homNay), lyDo is null, lyDo);
        }).ToList();
    }

    public Task<PagedResult<LichSuMuonDto>> ListMyHistoryAsync(PagingQuery query, CancellationToken cancellationToken = default)
    {
        var maNguoiDung = currentUser.UserId ?? throw new ForbiddenException("Cần đăng nhập để xem lịch sử mượn.");

        return PagedResult<LichSuMuonDto>.CreateAsync(
            db.ChiTietPhieuMuons.AsNoTracking()
                .Where(c => c.PhieuMuon.TheThuVien.BanDoc.MaNguoiDung == maNguoiDung
                            && (c.TrangThai == TrangThaiChiTietMuon.DaTra || c.TrangThai == TrangThaiChiTietMuon.Mat))
                .OrderByDescending(c => c.PhieuMuon.NgayMuon).ThenByDescending(c => c.MaChiTiet)
                .Select(c => new LichSuMuonDto(
                    c.MaChiTiet, c.MaPhieuMuon, c.BanSao.MaCaBiet, c.BanSao.MaDauSach, c.BanSao.DauSach.TenSach, c.BanSao.DauSach.AnhBia,
                    c.PhieuMuon.NgayMuon, c.HanTra, c.NgayTra, c.SoLanGiaHan, c.TrangThai, c.TinhTrangKhiTra)),
            query, cancellationToken);
    }

    // ---------------- Trả sách ----------------

    public async Task<ReturnPreviewDto> ReturnPreviewAsync(string maCaBiet, CancellationToken cancellationToken = default)
    {
        maCaBiet = maCaBiet.Trim();
        var quyDinh = await cauHinh.LayQuyDinhAsync(cancellationToken);
        var homNay = clock.Today;

        var item = await db.ChiTietPhieuMuons.AsNoTracking()
            .Where(c => c.BanSao.MaCaBiet == maCaBiet
                        && (c.TrangThai == TrangThaiChiTietMuon.DangMuon || c.TrangThai == TrangThaiChiTietMuon.QuaHan))
            .Select(c => new
            {
                c.MaChiTiet, c.MaPhieuMuon, c.BanSao.MaCaBiet, c.BanSao.MaDauSach, c.BanSao.DauSach.TenSach,
                c.BanSao.DauSach.GiaBia, c.HanTra, c.PhieuMuon.NgayMuon,
                c.PhieuMuon.TheThuVien.SoThe,
                BanDoc = new BanDocTomTatDto(
                    c.PhieuMuon.TheThuVien.BanDoc.MaBanDoc, c.PhieuMuon.TheThuVien.BanDoc.HoTen,
                    c.PhieuMuon.TheThuVien.BanDoc.LoaiBanDoc, c.PhieuMuon.TheThuVien.BanDoc.SoGiayTo),
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (item is null) throw await KhongDangMuonAsync(maCaBiet, cancellationToken);

        return new ReturnPreviewDto(
            item.MaChiTiet, item.MaPhieuMuon, item.MaCaBiet, item.MaDauSach, item.TenSach, item.GiaBia,
            item.BanDoc, item.SoThe, item.NgayMuon, item.HanTra,
            feeService.TinhSoNgayTre(item.HanTra, homNay),
            feeService.TinhPhiTreHan(item.HanTra, homNay, item.GiaBia, quyDinh));
    }

    public async Task<KetQuaTraSachDto> ReturnAsync(TraSachRequest request, CancellationToken cancellationToken = default)
    {
        var thuThu = currentUser.UserId ?? throw new ForbiddenException("Cần đăng nhập để nhận trả sách.");
        var maCaBiet = request.MaCaBiet.Trim();
        var huHong = request.TinhTrang == TinhTrangKhiTra.HuHong;
        if (huHong && request.PhanTramBoiThuong is not (>= 10 and <= 100))
            throw new BusinessRuleException("Phần trăm bồi thường khi hư hỏng phải từ 10 đến 100.");

        var quyDinh = await cauHinh.LayQuyDinhAsync(cancellationToken);
        var homNay = clock.Today;

        await using var tx = await db.BeginTransactionAsync(cancellationToken);

        var chiTiet = await db.ChiTietPhieuMuons
            .Include(c => c.BanSao).ThenInclude(b => b.DauSach)
            .Include(c => c.PhieuMuon).ThenInclude(p => p.TheThuVien)
            .FirstOrDefaultAsync(c => c.BanSao.MaCaBiet == maCaBiet
                                      && (c.TrangThai == TrangThaiChiTietMuon.DangMuon || c.TrangThai == TrangThaiChiTietMuon.QuaHan),
                cancellationToken)
            ?? throw await KhongDangMuonAsync(maCaBiet, cancellationToken);

        var banSao = chiTiet.BanSao;
        var giaBia = banSao.DauSach.GiaBia;
        var maBanDoc = chiTiet.PhieuMuon.TheThuVien.MaBanDoc;

        var soNgayTre = feeService.TinhSoNgayTre(chiTiet.HanTra, homNay);
        var phiTre = feeService.TinhPhiTreHan(chiTiet.HanTra, homNay, giaBia, quyDinh);
        var phiHuHong = huHong
            ? Math.Round(giaBia * request.PhanTramBoiThuong!.Value / 100m, 0, MidpointRounding.AwayFromZero)
            : 0m;

        chiTiet.NgayTra = clock.UtcNow;
        chiTiet.TrangThai = TrangThaiChiTietMuon.DaTra;
        chiTiet.TinhTrangKhiTra = request.TinhTrang;
        chiTiet.MaThuThuNhan = thuThu;

        ThemPhi(chiTiet, maBanDoc, LoaiPhi.TreHan, phiTre, $"Trả trễ {soNgayTre} ngày, sách {banSao.MaCaBiet}.");

        var chuyenChoDatTruoc = false;
        if (huHong)
        {
            banSao.TrangThai = TrangThaiBanSao.HuHong; // hư hỏng thì không chuyển cho người đặt trước
            ThemPhi(chiTiet, maBanDoc, LoaiPhi.HuHong, phiHuHong,
                $"Bồi thường hư hỏng {request.PhanTramBoiThuong}% giá bìa, sách {banSao.MaCaBiet}.");
        }
        else
        {
            chuyenChoDatTruoc = await reservationService.XuLyBanSaoDuocTraAsync(banSao, cancellationToken);
        }

        var phieuDaTraHet = !await db.ChiTietPhieuMuons.AnyAsync(
            c => c.MaPhieuMuon == chiTiet.MaPhieuMuon && c.MaChiTiet != chiTiet.MaChiTiet
                 && (c.TrangThai == TrangThaiChiTietMuon.DangMuon || c.TrangThai == TrangThaiChiTietMuon.QuaHan),
            cancellationToken);
        if (phieuDaTraHet) chiTiet.PhieuMuon.TrangThai = TrangThaiPhieuMuon.DaTraHet;

        GhiNhatKy("NhanTra", "ChiTietPhieuMuon", chiTiet.MaChiTiet.ToString(), new
        {
            maPhieuMuon = chiTiet.MaPhieuMuon, maCaBiet = banSao.MaCaBiet, maBanDoc,
            tinhTrang = request.TinhTrang.ToString(), soNgayTre, phiTre, phiHuHong, chuyenChoDatTruoc,
        });
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return new KetQuaTraSachDto(
            chiTiet.MaChiTiet, banSao.MaCaBiet, banSao.DauSach.TenSach, soNgayTre, phiTre, phiHuHong, chuyenChoDatTruoc, phieuDaTraHet);
    }

    // ---------------- Gia hạn ----------------

    public async Task<KetQuaGiaHanDto> RenewAsync(int maChiTiet, CancellationToken cancellationToken = default)
    {
        var nguoiThucHien = currentUser.UserId ?? throw new ForbiddenException("Cần đăng nhập để gia hạn.");
        var quyDinh = await cauHinh.LayQuyDinhAsync(cancellationToken);
        var homNay = clock.Today;

        var chiTiet = await db.ChiTietPhieuMuons
            .Include(c => c.BanSao)
            .Include(c => c.PhieuMuon).ThenInclude(p => p.TheThuVien).ThenInclude(t => t.BanDoc)
            .FirstOrDefaultAsync(c => c.MaChiTiet == maChiTiet, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy cuốn sách trong phiếu mượn.");

        var laNhanVien = currentUser.IsInRole(Roles.Admin) || currentUser.IsInRole(Roles.ThuThu);
        if (!laNhanVien && chiTiet.PhieuMuon.TheThuVien.BanDoc.MaNguoiDung != nguoiThucHien)
            throw new ForbiddenException("Bạn chỉ được gia hạn sách của chính mình.");

        var maDauSach = chiTiet.BanSao.MaDauSach;
        var coNguoiCho = await db.DatTruocs.AnyAsync(d => d.MaDauSach == maDauSach && d.TrangThai == TrangThaiDatTruoc.DangCho, cancellationToken);
        if (LyDoKhongGiaHan(chiTiet.TrangThai, chiTiet.HanTra, chiTiet.SoLanGiaHan, coNguoiCho, quyDinh, homNay) is { } lyDo)
            throw new BusinessRuleException(lyDo);

        var cu = chiTiet.HanTra;
        chiTiet.HanTra = cu.AddDays(quyDinh.SoNgayGiaHan);
        chiTiet.SoLanGiaHan++;
        db.GiaHans.Add(new GiaHan
        {
            ChiTiet = chiTiet,
            NgayGiaHan = clock.UtcNow,
            HanTraCu = cu,
            HanTraMoi = chiTiet.HanTra,
            MaNguoiThucHien = nguoiThucHien,
        });
        GhiNhatKy("GiaHan", "ChiTietPhieuMuon", chiTiet.MaChiTiet.ToString(), new
        {
            maCaBiet = chiTiet.BanSao.MaCaBiet,
            hanTraCu = cu.ToString("yyyy-MM-dd"),
            hanTraMoi = chiTiet.HanTra.ToString("yyyy-MM-dd"),
            lan = chiTiet.SoLanGiaHan,
        });
        await db.SaveChangesAsync(cancellationToken);

        return new KetQuaGiaHanDto(chiTiet.MaChiTiet, chiTiet.HanTra, chiTiet.SoLanGiaHan);
    }

    // ---------------- Báo mất ----------------

    public async Task<KetQuaBaoMatDto> ReportLostAsync(int maChiTiet, CancellationToken cancellationToken = default)
    {
        var thuThu = currentUser.UserId ?? throw new ForbiddenException("Cần đăng nhập để báo mất sách.");
        var quyDinh = await cauHinh.LayQuyDinhAsync(cancellationToken);
        var homNay = clock.Today;

        await using var tx = await db.BeginTransactionAsync(cancellationToken);

        var chiTiet = await db.ChiTietPhieuMuons
            .Include(c => c.BanSao).ThenInclude(b => b.DauSach)
            .Include(c => c.PhieuMuon).ThenInclude(p => p.TheThuVien)
            .FirstOrDefaultAsync(c => c.MaChiTiet == maChiTiet, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy cuốn sách trong phiếu mượn.");

        if (chiTiet.TrangThai is not (TrangThaiChiTietMuon.DangMuon or TrangThaiChiTietMuon.QuaHan))
            throw new BusinessRuleException("Cuốn sách này đã được trả hoặc đã báo mất trước đó.");

        var banSao = chiTiet.BanSao;
        var giaBia = banSao.DauSach.GiaBia;
        var maBanDoc = chiTiet.PhieuMuon.TheThuVien.MaBanDoc;
        var soNgayTre = feeService.TinhSoNgayTre(chiTiet.HanTra, homNay);
        var phiTre = feeService.TinhPhiTreHan(chiTiet.HanTra, homNay, giaBia, quyDinh);

        chiTiet.TrangThai = TrangThaiChiTietMuon.Mat;
        chiTiet.MaThuThuNhan = thuThu;
        banSao.TrangThai = TrangThaiBanSao.Mat;

        // QD06: bồi thường 100% giá bìa và phí trễ hạn đến ngày báo mất là hai khoản riêng.
        ThemPhi(chiTiet, maBanDoc, LoaiPhi.MatSach, giaBia, $"Bồi thường mất sách {banSao.MaCaBiet} (100% giá bìa).");
        ThemPhi(chiTiet, maBanDoc, LoaiPhi.TreHan, phiTre, $"Trễ hạn {soNgayTre} ngày đến ngày báo mất, sách {banSao.MaCaBiet}.");

        var phieuDaTraHet = !await db.ChiTietPhieuMuons.AnyAsync(
            c => c.MaPhieuMuon == chiTiet.MaPhieuMuon && c.MaChiTiet != chiTiet.MaChiTiet
                 && (c.TrangThai == TrangThaiChiTietMuon.DangMuon || c.TrangThai == TrangThaiChiTietMuon.QuaHan),
            cancellationToken);
        if (phieuDaTraHet) chiTiet.PhieuMuon.TrangThai = TrangThaiPhieuMuon.DaTraHet;

        GhiNhatKy("BaoMat", "ChiTietPhieuMuon", chiTiet.MaChiTiet.ToString(), new
        {
            maPhieuMuon = chiTiet.MaPhieuMuon, maCaBiet = banSao.MaCaBiet, maBanDoc, soNgayTre, phiMatSach = giaBia, phiTre,
        });
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return new KetQuaBaoMatDto(chiTiet.MaChiTiet, banSao.MaCaBiet, banSao.DauSach.TenSach, soNgayTre, giaBia, phiTre, giaBia + phiTre);
    }

    // ---------------- Hỗ trợ ----------------

    /// <summary>QD04: trả lý do không được gia hạn, null nếu được. Dùng chung cho gia hạn thật và danh sách của bạn đọc.</summary>
    private static string? LyDoKhongGiaHan(
        TrangThaiChiTietMuon trangThai, DateOnly hanTra, byte soLanGiaHan, bool coNguoiCho, QuyDinh quyDinh, DateOnly homNay)
    {
        if (trangThai is TrangThaiChiTietMuon.DaTra or TrangThaiChiTietMuon.Mat)
            return "Cuốn sách này đã được trả hoặc đã báo mất, không thể gia hạn.";
        if (trangThai == TrangThaiChiTietMuon.QuaHan || hanTra < homNay)
            return "Sách đã quá hạn nên không thể gia hạn. Vui lòng trả sách.";
        if (soLanGiaHan >= quyDinh.SoLanGiaHanToiDa)
            return $"Đã hết lượt gia hạn ({soLanGiaHan}/{quyDinh.SoLanGiaHanToiDa} lần).";
        if (coNguoiCho)
            return "Đầu sách này đang có người đặt trước nên không thể gia hạn.";
        return null;
    }

    /// <summary>"12.000 đ" – không phụ thuộc culture của máy chủ.</summary>
    private static string DinhDangTien(decimal soTien)
        => soTien.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '.') + " đ";

    private async Task<TheThuVien> TimTheAsync(string soThe, bool asNoTracking, CancellationToken cancellationToken)
    {
        soThe = soThe.Trim();
        var the = db.TheThuViens.Include(t => t.BanDoc).Where(t => t.SoThe == soThe);
        if (asNoTracking) the = the.AsNoTracking();
        return await the.FirstOrDefaultAsync(cancellationToken)
               ?? throw new NotFoundException($"Không tìm thấy thẻ thư viện số {soThe}.");
    }

    /// <summary>Không có cuốn đang mượn ứng với mã: 404 nếu mã không tồn tại, 400 nếu bản sao không ở trạng thái đang mượn.</summary>
    private async Task<DomainException> KhongDangMuonAsync(string maCaBiet, CancellationToken cancellationToken)
        => await db.BanSaos.AnyAsync(b => b.MaCaBiet == maCaBiet, cancellationToken)
            ? new BusinessRuleException($"Bản sao {maCaBiet} hiện không nằm trong phiếu mượn nào đang mở.")
            : (DomainException)new NotFoundException($"Không tìm thấy bản sao có mã {maCaBiet}.");

    /// <summary>KhoanPhi.SoTien có CHECK &gt; 0 nên khoản 0 đồng không được tạo.</summary>
    private void ThemPhi(ChiTietPhieuMuon chiTiet, int maBanDoc, LoaiPhi loai, decimal soTien, string ghiChu)
    {
        if (soTien <= 0) return;
        db.KhoanPhis.Add(new KhoanPhi
        {
            MaBanDoc = maBanDoc,
            ChiTiet = chiTiet,
            LoaiPhi = loai,
            SoTien = soTien,
            NgayLap = clock.UtcNow,
            TrangThai = TrangThaiPhi.ChuaThanhToan,
            GhiChu = ghiChu,
        });
    }

    private void GhiNhatKy(string hanhDong, string doiTuong, string maDoiTuong, object chiTiet)
        => db.NhatKys.Add(new NhatKy
        {
            MaNguoiDung = currentUser.UserId,
            HanhDong = hanhDong,
            DoiTuong = doiTuong,
            MaDoiTuong = maDoiTuong,
            ThoiGian = clock.UtcNow,
            ChiTiet = JsonSerializer.Serialize(chiTiet),
        });
}
