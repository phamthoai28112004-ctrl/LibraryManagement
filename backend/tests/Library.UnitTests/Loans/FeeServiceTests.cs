using System.Text.Json;
using Library.Application.Features.Admin;
using Library.Application.Features.Fees;
using Library.Application.Features.Fees.Dtos;
using Library.Domain.Enums;
using Library.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Library.UnitTests.Loans;

public class FeeServiceTests : LoanTestBase
{
    private static readonly DateOnly Han = new(2026, 3, 10);

    // ---------- TinhPhiTreHan (QD05) ----------

    [Theory]
    [InlineData(0, 0)]        // đúng hạn
    [InlineData(1, 2_000)]    // trễ 1 ngày
    [InlineData(6, 12_000)]   // trễ 6 ngày
    [InlineData(-3, 0)]       // trả sớm không âm
    public async Task TinhPhiTreHan_TheoSoNgayTre(int soNgayTre, decimal ketQua)
    {
        await using var scope = Host.NewScope();
        var fee = Service<IFeeService>(scope);

        Assert.Equal(ketQua, fee.TinhPhiTreHan(Han, Han.AddDays(soNgayTre), giaBia: 100_000, new QuyDinh()));
    }

    [Fact]
    public async Task TinhPhiTreHan_VuotGiaBia_BangGiaBia()
    {
        await using var scope = Host.NewScope();
        var fee = Service<IFeeService>(scope);

        // 100 ngày × 2.000 = 200.000 > giá bìa 50.000
        Assert.Equal(50_000, fee.TinhPhiTreHan(Han, Han.AddDays(100), giaBia: 50_000, new QuyDinh()));
        // đúng bằng giá bìa vẫn là giá bìa
        Assert.Equal(50_000, fee.TinhPhiTreHan(Han, Han.AddDays(25), giaBia: 50_000, new QuyDinh()));
    }

    [Fact]
    public async Task TinhPhiTreHan_DocDonGiaTuQuyDinh_KhongVietCung()
    {
        await using var scope = Host.NewScope();
        var fee = Service<IFeeService>(scope);
        Assert.Equal(15_000, fee.TinhPhiTreHan(Han, Han.AddDays(3), 100_000, new QuyDinh { PhiTreHanMoiNgay = 5_000 }));

        // Đổi đơn giá trong CauHinh → quy định đọc ra từ DB, phí đổi theo.
        DangNhapAdmin();
        var cauHinh = Service<ICauHinhService>(scope);
        await cauHinh.CapNhatQuyDinhAsync(new QuyDinh { PhiTreHanMoiNgay = 3_000 });
        var quyDinh = await cauHinh.LayQuyDinhAsync();

        Assert.Equal(3_000, quyDinh.PhiTreHanMoiNgay);
        Assert.Equal(9_000, fee.TinhPhiTreHan(Han, Han.AddDays(3), 100_000, quyDinh));
    }

    // ---------- Thu / miễn phí ----------

    [Fact]
    public async Task Pay_ThanhCong_GhiThuThuNgayThanhToanVaNhatKy()
    {
        var doc = await TaoBanDocAsync("Phí A");
        await GhiPhiAsync(doc, 12_000);
        await using var scope = Host.NewScope();
        var fee = Service<IFeeService>(scope);
        var ma = await Db(scope).KhoanPhis.Select(f => f.MaKhoanPhi).SingleAsync();

        var dto = await fee.PayAsync(ma);

        Assert.Equal(TrangThaiPhi.DaThanhToan, dto.TrangThai);
        Assert.NotNull(dto.NgayThanhToan);
        var db = Db(scope);
        var phi = await db.KhoanPhis.AsNoTracking().SingleAsync();
        Assert.Equal(ThuThuId, phi.MaThuThuThu);
        var nhatKy = await db.NhatKys.AsNoTracking().SingleAsync(x => x.HanhDong == "ThuPhi");
        Assert.Equal(ma.ToString(), nhatKy.MaDoiTuong);
        Assert.Equal(ThuThuId, nhatKy.MaNguoiDung);

        await Assert.ThrowsAsync<BusinessRuleException>(() => fee.PayAsync(ma)); // đã thu rồi
        await Assert.ThrowsAsync<NotFoundException>(() => fee.PayAsync(9999));
    }

    [Fact]
    public async Task Waive_ThanhCong_GhiLyDoVaNhatKy_KhongMienKhoanDaThu()
    {
        var doc = await TaoBanDocAsync("Phí B");
        await GhiPhiAsync(doc, 20_000);
        await GhiPhiAsync(doc, 30_000, TrangThaiPhi.DaThanhToan);
        await using var scope = Host.NewScope();
        var fee = Service<IFeeService>(scope);
        var db = Db(scope);
        var chua = await db.KhoanPhis.Where(f => f.TrangThai == TrangThaiPhi.ChuaThanhToan).Select(f => f.MaKhoanPhi).SingleAsync();
        var daThu = await db.KhoanPhis.Where(f => f.TrangThai == TrangThaiPhi.DaThanhToan).Select(f => f.MaKhoanPhi).SingleAsync();
        DangNhapAdmin();

        var dto = await fee.WaiveAsync(chua, new MienPhiRequest("  Hoàn cảnh khó khăn "));

        Assert.Equal(TrangThaiPhi.Mien, dto.TrangThai);
        Assert.Contains("Hoàn cảnh khó khăn", dto.GhiChu);
        var nhatKy = await db.NhatKys.AsNoTracking().SingleAsync(x => x.HanhDong == "MienPhi");
        Assert.Equal(AdminId, nhatKy.MaNguoiDung);
        using (var json = JsonDocument.Parse(nhatKy.ChiTiet!))
            Assert.Equal("Hoàn cảnh khó khăn", json.RootElement.GetProperty("lyDo").GetString());

        await Assert.ThrowsAsync<BusinessRuleException>(() => fee.WaiveAsync(daThu, new MienPhiRequest("x")));
        await Assert.ThrowsAsync<BusinessRuleException>(() => fee.WaiveAsync(chua, new MienPhiRequest("lần hai")));
        await Assert.ThrowsAsync<BusinessRuleException>(() => fee.WaiveAsync(chua, new MienPhiRequest("   ")));
    }

    [Fact]
    public async Task List_LocTheoTrangThaiBanDocVaLoai_MoiNhatTruoc()
    {
        var a = await TaoBanDocAsync("Phí C");
        var b = await TaoBanDocAsync("Phí D");
        await GhiPhiAsync(a, 10_000);
        await GhiPhiAsync(a, 50_000, TrangThaiPhi.DaThanhToan, LoaiPhi.HuHong);
        await GhiPhiAsync(b, 70_000, loai: LoaiPhi.MatSach);
        await using var scope = Host.NewScope();
        var fee = Service<IFeeService>(scope);

        var tatCa = await fee.ListAsync(new FeeListQuery());
        var chuaCuaA = await fee.ListAsync(new FeeListQuery { MaBanDoc = a.MaBanDoc, TrangThai = TrangThaiPhi.ChuaThanhToan });
        var mat = await fee.ListAsync(new FeeListQuery { LoaiPhi = LoaiPhi.MatSach });

        Assert.Equal(3, tatCa.TotalItems);
        Assert.Equal(tatCa.Items.Select(x => x.MaKhoanPhi).OrderByDescending(x => x), tatCa.Items.Select(x => x.MaKhoanPhi));
        Assert.Equal(10_000, Assert.Single(chuaCuaA.Items).SoTien);
        Assert.Equal("Phí D", Assert.Single(mat.Items).HoTenBanDoc);
    }
}
