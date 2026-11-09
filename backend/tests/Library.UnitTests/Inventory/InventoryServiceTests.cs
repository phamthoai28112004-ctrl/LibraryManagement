using Library.Application.Features.Inventory;
using Library.Application.Features.Inventory.Dtos;
using Library.Application.Features.Inventory.Validators;
using Library.Domain.Entities;
using Library.Domain.Enums;
using Library.Domain.Exceptions;
using Library.UnitTests.Loans;
using Microsoft.EntityFrameworkCore;

namespace Library.UnitTests.Inventory;

public class InventoryServiceTests : LoanTestBase
{
    private async Task<T> GoiAsync<T>(Func<IInventoryService, Task<T>> goi)
    {
        await using var scope = Host.NewScope();
        return await goi(Service<IInventoryService>(scope));
    }

    private Task<DotKiemKeDto> TaoDotAsync(string? phamVi = null)
        => GoiAsync(s => s.CreateAsync(new TaoDotKiemKeRequest("Đợt thử", phamVi)));

    private Task<KetQuaQuetKiemKeDto> QuetAsync(int dot, string ma, KetQuaKiemKe? ketQua = null, string? ghiChu = null)
        => GoiAsync(s => s.ScanAsync(dot, new QuetKiemKeRequest(ma, ketQua, ghiChu)));

    private Task<KetQuaHoanTatKiemKeDto> HoanTatAsync(int dot, bool apDung)
        => GoiAsync(s => s.CompleteAsync(dot, new HoanTatKiemKeRequest(apDung)));

    private async Task DatViTriAsync(string maCaBiet, string viTri)
    {
        await using var scope = Host.NewScope();
        var db = Db(scope);
        (await db.BanSaos.SingleAsync(b => b.MaCaBiet == maCaBiet)).ViTriKe = viTri;
        await db.SaveChangesAsync();
    }

    private async Task DatTrangThaiAsync(string maCaBiet, TrangThaiBanSao trangThai)
    {
        await using var scope = Host.NewScope();
        var db = Db(scope);
        (await db.BanSaos.SingleAsync(b => b.MaCaBiet == maCaBiet)).TrangThai = trangThai;
        await db.SaveChangesAsync();
    }

    private async Task<ChiTietKiemKe> DocChiTietAsync(int dot, string maCaBiet)
    {
        await using var scope = Host.NewScope();
        return await Db(scope).ChiTietKiemKes.AsNoTracking()
            .SingleAsync(c => c.MaDotKiemKe == dot && c.BanSao.MaCaBiet == maCaBiet);
    }

    // ---------------- Tạo đợt ----------------

    [Fact]
    public async Task Create_toan_kho_chi_lay_ban_SanSang_va_DangGiu()
    {
        var (_, ma) = await TaoSachAsync(soBan: 4);
        await DatTrangThaiAsync(ma[1], TrangThaiBanSao.DangGiu);
        await DatTrangThaiAsync(ma[2], TrangThaiBanSao.HuHong);
        await DatTrangThaiAsync(ma[3], TrangThaiBanSao.DangMuon);

        var dot = await TaoDotAsync();

        Assert.Equal(2, dot.TongSoCanKiem);
        Assert.Equal(TrangThaiKiemKe.DangThucHien, dot.TrangThai);
        Assert.Equal(ThuThuId, dot.MaNguoiTao);
        Assert.Equal(TrangThaiBanSao.DangGiu, (await DocChiTietAsync(dot.MaDotKiemKe, ma[1])).TrangThaiHeThong);
    }

    [Fact]
    public async Task Create_co_pham_vi_loc_theo_tien_to_ViTriKe()
    {
        var (_, ma) = await TaoSachAsync(soBan: 3);
        await DatViTriAsync(ma[0], "A1-01");
        await DatViTriAsync(ma[1], "B1-01");

        var dot = await TaoDotAsync(" A1 ");

        Assert.Equal(1, dot.TongSoCanKiem);
        Assert.Equal("A1", dot.PhamVi);
    }

    // ---------------- Quét ----------------

    [Fact]
    public async Task Scan_ma_trong_danh_sach_mac_dinh_CoMat_va_cap_nhat_tien_do()
    {
        var (_, ma) = await TaoSachAsync(soBan: 2);
        var dot = await TaoDotAsync();

        var ketQua = await QuetAsync(dot.MaDotKiemKe, ma[0]);

        Assert.Equal(KetQuaKiemKe.CoMat, ketQua.ChiTiet.KetQua);
        Assert.Equal(Host.Clock.UtcNow, ketQua.ChiTiet.ThoiGianQuet);
        Assert.Equal(2, ketQua.Dot.TongSoCanKiem);
        Assert.Equal(1, ketQua.Dot.SoDaQuet);
    }

    [Fact]
    public async Task Scan_lai_sua_duoc_ket_qua_va_khong_tao_dong_moi()
    {
        var (_, ma) = await TaoSachAsync(soBan: 1);
        var dot = await TaoDotAsync();

        await QuetAsync(dot.MaDotKiemKe, ma[0]);
        var ketQua = await QuetAsync(dot.MaDotKiemKe, ma[0], KetQuaKiemKe.HuHong, "Rách bìa");

        Assert.Equal(KetQuaKiemKe.HuHong, ketQua.ChiTiet.KetQua);
        Assert.Equal("Rách bìa", ketQua.ChiTiet.GhiChu);
        Assert.Equal(1, ketQua.Dot.TongSoCanKiem);
        Assert.Equal(1, ketQua.Dot.SoHuHong);
        Assert.Equal(0, ketQua.Dot.SoCoMat);
    }

    [Fact]
    public async Task Scan_ma_ngoai_danh_sach_them_dong_Thua_va_khong_tinh_vao_tien_do()
    {
        var (_, ma) = await TaoSachAsync(soBan: 2);
        await DatTrangThaiAsync(ma[1], TrangThaiBanSao.DangMuon);
        var dot = await TaoDotAsync();

        var ketQua = await QuetAsync(dot.MaDotKiemKe, ma[1], KetQuaKiemKe.HuHong);

        Assert.Equal(KetQuaKiemKe.Thua, ketQua.ChiTiet.KetQua);
        Assert.Equal(TrangThaiBanSao.DangMuon, ketQua.ChiTiet.TrangThaiHeThong);
        Assert.Equal(1, ketQua.Dot.TongSoCanKiem);
        Assert.Equal(0, ketQua.Dot.SoDaQuet);
        Assert.Equal(1, ketQua.Dot.SoThua);
    }

    [Fact]
    public async Task Scan_lai_dong_Thua_van_la_Thua()
    {
        var (_, ma) = await TaoSachAsync(soBan: 1);
        await DatTrangThaiAsync(ma[0], TrangThaiBanSao.DangMuon);
        var dot = await TaoDotAsync();

        await QuetAsync(dot.MaDotKiemKe, ma[0]);
        var ketQua = await QuetAsync(dot.MaDotKiemKe, ma[0], KetQuaKiemKe.CoMat);

        Assert.Equal(KetQuaKiemKe.Thua, ketQua.ChiTiet.KetQua);
        Assert.Equal(1, ketQua.Dot.SoThua);
    }

    [Fact]
    public async Task Scan_ma_khong_ton_tai_404()
    {
        var dot = await TaoDotAsync();
        await Assert.ThrowsAsync<NotFoundException>(() => QuetAsync(dot.MaDotKiemKe, "CB999999"));
    }

    [Fact]
    public async Task Scan_dot_khong_ton_tai_404()
    {
        var (_, ma) = await TaoSachAsync();
        await Assert.ThrowsAsync<NotFoundException>(() => QuetAsync(9999, ma[0]));
    }

    [Fact]
    public async Task Scan_dot_da_hoan_tat_bi_tu_choi()
    {
        var (_, ma) = await TaoSachAsync();
        var dot = await TaoDotAsync();
        await HoanTatAsync(dot.MaDotKiemKe, apDung: false);

        await Assert.ThrowsAsync<BusinessRuleException>(() => QuetAsync(dot.MaDotKiemKe, ma[0]));
    }

    [Theory]
    [InlineData(KetQuaKiemKe.Thieu, false)]
    [InlineData(KetQuaKiemKe.Thua, false)]
    [InlineData(KetQuaKiemKe.CoMat, true)]
    [InlineData(KetQuaKiemKe.HuHong, true)]
    public void Validator_chi_nhan_CoMat_hoac_HuHong(KetQuaKiemKe ketQua, bool hopLe)
    {
        var result = new QuetKiemKeRequestValidator().Validate(new QuetKiemKeRequest("CB000001", ketQua, null));
        Assert.Equal(hopLe, result.IsValid);
    }

    // ---------------- Hoàn tất ----------------

    [Fact]
    public async Task Complete_khong_ap_dung_danh_dau_Thieu_nhung_khong_doi_ban_sao()
    {
        var (_, ma) = await TaoSachAsync(soBan: 2);
        var dot = await TaoDotAsync();
        await QuetAsync(dot.MaDotKiemKe, ma[0], KetQuaKiemKe.HuHong);

        var ketQua = await HoanTatAsync(dot.MaDotKiemKe, apDung: false);

        Assert.Equal(TrangThaiKiemKe.DaHoanTat, ketQua.Dot.TrangThai);
        Assert.Equal(Host.Clock.UtcNow, ketQua.Dot.NgayKetThuc);
        Assert.Equal(1, ketQua.Dot.SoThieu);
        Assert.Equal(0, ketQua.SoChuyenMat + ketQua.SoChuyenHuHong);
        Assert.Equal(TrangThaiBanSao.SanSang, (await DocBanSaoAsync(ma[0])).TrangThai);
        Assert.Equal(TrangThaiBanSao.SanSang, (await DocBanSaoAsync(ma[1])).TrangThai);
    }

    [Fact]
    public async Task Complete_ap_dung_chuyen_Thieu_sang_Mat_HuHong_sang_HuHong_CoMat_giu_nguyen()
    {
        var (_, ma) = await TaoSachAsync(soBan: 3);
        var dot = await TaoDotAsync();
        await QuetAsync(dot.MaDotKiemKe, ma[0]);
        await QuetAsync(dot.MaDotKiemKe, ma[1], KetQuaKiemKe.HuHong);

        var ketQua = await HoanTatAsync(dot.MaDotKiemKe, apDung: true);

        Assert.Equal(1, ketQua.SoChuyenMat);
        Assert.Equal(1, ketQua.SoChuyenHuHong);
        Assert.Equal(TrangThaiBanSao.SanSang, (await DocBanSaoAsync(ma[0])).TrangThai);
        Assert.Equal(TrangThaiBanSao.HuHong, (await DocBanSaoAsync(ma[1])).TrangThai);
        Assert.Equal(TrangThaiBanSao.Mat, (await DocBanSaoAsync(ma[2])).TrangThai);
    }

    [Fact]
    public async Task Complete_ap_dung_khong_dong_den_ban_sao_dong_Thua()
    {
        var (_, ma) = await TaoSachAsync(soBan: 1);
        await DatTrangThaiAsync(ma[0], TrangThaiBanSao.HuHong);
        var dot = await TaoDotAsync();
        await QuetAsync(dot.MaDotKiemKe, ma[0]);

        var ketQua = await HoanTatAsync(dot.MaDotKiemKe, apDung: true);

        Assert.Equal(0, ketQua.SoChuyenMat + ketQua.SoBoQua);
        Assert.Equal(TrangThaiBanSao.HuHong, (await DocBanSaoAsync(ma[0])).TrangThai);
    }

    [Fact]
    public async Task Complete_ap_dung_bo_qua_ban_sao_da_cho_muon_sau_khi_tao_dot()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync(soBan: 1);
        var dot = await TaoDotAsync();
        await GhiDangMuonAsync(doc, ma[0], Today.AddDays(10));

        var ketQua = await HoanTatAsync(dot.MaDotKiemKe, apDung: true);

        Assert.Equal(1, ketQua.SoBoQua);
        Assert.Equal(0, ketQua.SoChuyenMat);
        Assert.Equal(TrangThaiBanSao.DangMuon, (await DocBanSaoAsync(ma[0])).TrangThai);
    }

    [Fact]
    public async Task Complete_ap_dung_ban_dang_giu_tra_DatTruoc_ve_hang_cho_va_thong_bao()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var (maDauSach, ma) = await TaoSachAsync(soBan: 1);
        var ngayDat = Host.Clock.UtcNow.AddDays(-5);
        var maDatTruoc = await GhiDatTruocAsync(doc, maDauSach, TrangThaiDatTruoc.DangGiuSach, ngayDat, giuBanSao: ma[0]);
        var dot = await TaoDotAsync();

        var ketQua = await HoanTatAsync(dot.MaDotKiemKe, apDung: true);

        Assert.Equal(1, ketQua.SoLuotGiuBiThuHoi);
        Assert.Equal(TrangThaiBanSao.Mat, (await DocBanSaoAsync(ma[0])).TrangThai);

        await using var scope = Host.NewScope();
        var db = Db(scope);
        var datTruoc = await db.DatTruocs.AsNoTracking().SingleAsync(d => d.MaDatTruoc == maDatTruoc);
        Assert.Equal(TrangThaiDatTruoc.DangCho, datTruoc.TrangThai);
        Assert.Null(datTruoc.MaBanSaoGiu);
        Assert.Null(datTruoc.HanGiu);
        Assert.Equal(ngayDat, datTruoc.NgayDat);
        Assert.Equal(1, await db.ThongBaos.CountAsync(t => t.MaNguoiDung == doc.MaNguoiDung));
    }

    [Fact]
    public async Task Complete_ap_dung_ban_giu_cho_YeuCauMuon_thi_huy_yeu_cau_va_thong_bao()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var (_, ma) = await TaoSachAsync(soBan: 1);
        await DatTrangThaiAsync(ma[0], TrangThaiBanSao.DangGiu);

        int maYeuCau;
        await using (var scope = Host.NewScope())
        {
            var db = Db(scope);
            var yeuCau = new YeuCauMuon
            {
                MaBanDoc = doc.MaBanDoc,
                MaBanSao = (await DocBanSaoAsync(ma[0])).MaBanSao,
                NgayYeuCau = Host.Clock.UtcNow,
                HanNhan = Host.Clock.UtcNow.AddDays(2),
                TrangThai = TrangThaiYeuCauMuon.ChoNhan,
            };
            db.YeuCauMuons.Add(yeuCau);
            await db.SaveChangesAsync();
            maYeuCau = yeuCau.MaYeuCau;
        }

        var dot = await TaoDotAsync();
        await QuetAsync(dot.MaDotKiemKe, ma[0], KetQuaKiemKe.HuHong);

        var ketQua = await HoanTatAsync(dot.MaDotKiemKe, apDung: true);

        Assert.Equal(1, ketQua.SoLuotGiuBiThuHoi);
        Assert.Equal(TrangThaiBanSao.HuHong, (await DocBanSaoAsync(ma[0])).TrangThai);

        await using var scope2 = Host.NewScope();
        var db2 = Db(scope2);
        Assert.Equal(TrangThaiYeuCauMuon.DaHuy, (await db2.YeuCauMuons.AsNoTracking().SingleAsync(y => y.MaYeuCau == maYeuCau)).TrangThai);
        Assert.Equal(1, await db2.ThongBaos.CountAsync(t => t.MaNguoiDung == doc.MaNguoiDung));
    }

    [Fact]
    public async Task Complete_khong_ap_dung_khong_thu_hoi_luot_giu()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var (maDauSach, ma) = await TaoSachAsync(soBan: 1);
        var maDatTruoc = await GhiDatTruocAsync(doc, maDauSach, TrangThaiDatTruoc.DangGiuSach, giuBanSao: ma[0]);
        var dot = await TaoDotAsync();

        await HoanTatAsync(dot.MaDotKiemKe, apDung: false);

        await using var scope = Host.NewScope();
        Assert.Equal(TrangThaiDatTruoc.DangGiuSach,
            (await Db(scope).DatTruocs.AsNoTracking().SingleAsync(d => d.MaDatTruoc == maDatTruoc)).TrangThai);
        Assert.Equal(TrangThaiBanSao.DangGiu, (await DocBanSaoAsync(ma[0])).TrangThai);
    }

    [Fact]
    public async Task Complete_hai_lan_bi_tu_choi()
    {
        var dot = await TaoDotAsync();
        await HoanTatAsync(dot.MaDotKiemKe, apDung: false);

        await Assert.ThrowsAsync<BusinessRuleException>(() => HoanTatAsync(dot.MaDotKiemKe, apDung: true));
    }

    // ---------------- Xem đợt ----------------

    [Fact]
    public async Task Get_tra_tien_do_va_dong_quet_gan_nhat_truoc()
    {
        var (_, ma) = await TaoSachAsync(soBan: 3);
        await DatViTriAsync(ma[0], "A");
        await DatViTriAsync(ma[1], "B");
        await DatViTriAsync(ma[2], "C");
        var dot = await TaoDotAsync();

        await QuetAsync(dot.MaDotKiemKe, ma[2]);

        var chiTiet = await GoiAsync(s => s.GetAsync(dot.MaDotKiemKe, new Application.Common.PagingQuery()));

        Assert.Equal(1, chiTiet.Dot.SoDaQuet);
        Assert.Equal(3, chiTiet.ChiTiets.TotalItems);
        Assert.Equal([ma[2], ma[0], ma[1]], chiTiet.ChiTiets.Items.Select(x => x.MaCaBiet));
    }

    [Fact]
    public async Task Get_khong_ton_tai_404()
        => await Assert.ThrowsAsync<NotFoundException>(() => GoiAsync(s => s.GetAsync(9999, new Application.Common.PagingQuery())));

    [Fact]
    public async Task List_moi_nhat_truoc()
    {
        var cu = await TaoDotAsync();
        Host.Clock.UtcNow = Host.Clock.UtcNow.AddMinutes(1);
        var moi = await TaoDotAsync();

        var trang = await GoiAsync(s => s.ListAsync(new Application.Common.PagingQuery()));

        Assert.Equal([moi.MaDotKiemKe, cu.MaDotKiemKe], trang.Items.Select(x => x.MaDotKiemKe));
    }
}
