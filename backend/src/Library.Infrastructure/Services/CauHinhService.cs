using System.Globalization;
using System.Text.Json;
using Library.Application.Abstractions;
using Library.Application.Features.Admin;
using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Library.Infrastructure.Services;

public class CauHinhService(IAppDbContext db, IMemoryCache cache, IClock clock, ICurrentUser currentUser) : ICauHinhService
{
    private const string CacheKey = "CauHinh:QuyDinh";
    private static readonly QuyDinh MacDinh = new();

    public async Task<QuyDinh> LayQuyDinhAsync(CancellationToken cancellationToken = default)
    {
        if (cache.TryGetValue(CacheKey, out QuyDinh? cached) && cached is not null)
            return cached;

        var values = await db.CauHinhs.AsNoTracking().ToDictionaryAsync(x => x.MaKhoa, x => x.GiaTri, cancellationToken);
        var quyDinh = new QuyDinh
        {
            SoThangHieuLucThe = DocInt(values, CauHinhKeys.SoThangHieuLucThe, MacDinh.SoThangHieuLucThe),
            SoCuonToiDa = DocInt(values, CauHinhKeys.SoCuonToiDa, MacDinh.SoCuonToiDa),
            SoNgayMuon = DocInt(values, CauHinhKeys.SoNgayMuon, MacDinh.SoNgayMuon),
            SoLanGiaHanToiDa = DocInt(values, CauHinhKeys.SoLanGiaHanToiDa, MacDinh.SoLanGiaHanToiDa),
            SoNgayGiaHan = DocInt(values, CauHinhKeys.SoNgayGiaHan, MacDinh.SoNgayGiaHan),
            PhiTreHanMoiNgay = values.TryGetValue(CauHinhKeys.PhiTreHanMoiNgay, out var phi)
                && decimal.TryParse(phi, NumberStyles.Number, CultureInfo.InvariantCulture, out var p) ? p : MacDinh.PhiTreHanMoiNgay,
            SoDatTruocToiDa = DocInt(values, CauHinhKeys.SoDatTruocToiDa, MacDinh.SoDatTruocToiDa),
            SoNgayGiuDatTruoc = DocInt(values, CauHinhKeys.SoNgayGiuDatTruoc, MacDinh.SoNgayGiuDatTruoc),
            SoNgayNhanYeuCauMuon = DocInt(values, CauHinhKeys.SoNgayNhanYeuCauMuon, MacDinh.SoNgayNhanYeuCauMuon),
        };

        cache.Set(CacheKey, quyDinh);
        return quyDinh;
    }

    public async Task CapNhatQuyDinhAsync(QuyDinh quyDinh, CancellationToken cancellationToken = default)
    {
        var moi = new Dictionary<string, string>
        {
            [CauHinhKeys.SoThangHieuLucThe] = Chuoi(quyDinh.SoThangHieuLucThe),
            [CauHinhKeys.SoCuonToiDa] = Chuoi(quyDinh.SoCuonToiDa),
            [CauHinhKeys.SoNgayMuon] = Chuoi(quyDinh.SoNgayMuon),
            [CauHinhKeys.SoLanGiaHanToiDa] = Chuoi(quyDinh.SoLanGiaHanToiDa),
            [CauHinhKeys.SoNgayGiaHan] = Chuoi(quyDinh.SoNgayGiaHan),
            [CauHinhKeys.PhiTreHanMoiNgay] = quyDinh.PhiTreHanMoiNgay.ToString("0", CultureInfo.InvariantCulture),
            [CauHinhKeys.SoDatTruocToiDa] = Chuoi(quyDinh.SoDatTruocToiDa),
            [CauHinhKeys.SoNgayGiuDatTruoc] = Chuoi(quyDinh.SoNgayGiuDatTruoc),
            [CauHinhKeys.SoNgayNhanYeuCauMuon] = Chuoi(quyDinh.SoNgayNhanYeuCauMuon),
        };

        var rows = await db.CauHinhs.Where(x => moi.Keys.Contains(x.MaKhoa)).ToDictionaryAsync(x => x.MaKhoa, cancellationToken);
        var thayDoi = new Dictionary<string, object>();
        foreach (var (khoa, giaTri) in moi)
        {
            if (rows.TryGetValue(khoa, out var row))
            {
                if (row.GiaTri == giaTri) continue;
                thayDoi[khoa] = new { cu = row.GiaTri, moi = giaTri };
                row.GiaTri = giaTri;
            }
            else
            {
                thayDoi[khoa] = new { cu = (string?)null, moi = giaTri };
                db.CauHinhs.Add(new CauHinh { MaKhoa = khoa, GiaTri = giaTri });
            }
        }

        if (thayDoi.Count == 0) return;

        db.NhatKys.Add(new NhatKy
        {
            MaNguoiDung = currentUser.UserId,
            HanhDong = "SuaQuyDinh",
            DoiTuong = "CauHinh",
            ThoiGian = clock.UtcNow,
            ChiTiet = JsonSerializer.Serialize(thayDoi),
        });
        await db.SaveChangesAsync(cancellationToken);
        cache.Remove(CacheKey);
    }

    public Task<string?> LayGiaTriAsync(string maKhoa, CancellationToken cancellationToken = default)
        => db.CauHinhs.AsNoTracking().Where(x => x.MaKhoa == maKhoa).Select(x => x.GiaTri).FirstOrDefaultAsync(cancellationToken);

    public async Task DatGiaTriAsync(string maKhoa, string giaTri, CancellationToken cancellationToken = default)
    {
        var row = await db.CauHinhs.FirstOrDefaultAsync(x => x.MaKhoa == maKhoa, cancellationToken);
        if (row is null) db.CauHinhs.Add(new CauHinh { MaKhoa = maKhoa, GiaTri = giaTri });
        else row.GiaTri = giaTri;

        await db.SaveChangesAsync(cancellationToken);
        cache.Remove(CacheKey);
    }

    private static int DocInt(Dictionary<string, string> values, string khoa, int macDinh)
        => values.TryGetValue(khoa, out var s) && int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : macDinh;

    private static string Chuoi(int value) => value.ToString(CultureInfo.InvariantCulture);
}
