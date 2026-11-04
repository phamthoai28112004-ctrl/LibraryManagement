using Library.Application.Features.Admin;
using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Persistence.Configurations;

public class CauHinhConfiguration : IEntityTypeConfiguration<CauHinh>
{
    public void Configure(EntityTypeBuilder<CauHinh> builder)
    {
        builder.ToTable("CauHinh");
        builder.HasKey(x => x.MaKhoa);
        builder.Property(x => x.MaKhoa).HasMaxLength(50).IsUnicode(false);
        builder.Property(x => x.GiaTri).HasMaxLength(100).IsRequired();
        builder.Property(x => x.MoTa).HasMaxLength(300);

        // NgayChayTacVuNen không seed: DailyJobService tự tạo khi chạy lần đầu.
        builder.HasData(
            new CauHinh { MaKhoa = CauHinhKeys.SoThangHieuLucThe, GiaTri = "12", MoTa = "QD01: Số tháng hiệu lực của thẻ thư viện" },
            new CauHinh { MaKhoa = CauHinhKeys.SoCuonToiDa, GiaTri = "5", MoTa = "QD02: Số cuốn mượn đồng thời tối đa" },
            new CauHinh { MaKhoa = CauHinhKeys.SoNgayMuon, GiaTri = "14", MoTa = "QD03: Số ngày mượn mỗi lần" },
            new CauHinh { MaKhoa = CauHinhKeys.SoLanGiaHanToiDa, GiaTri = "1", MoTa = "QD04: Số lần gia hạn tối đa mỗi cuốn" },
            new CauHinh { MaKhoa = CauHinhKeys.SoNgayGiaHan, GiaTri = "7", MoTa = "QD04: Số ngày cộng thêm mỗi lần gia hạn" },
            new CauHinh { MaKhoa = CauHinhKeys.PhiTreHanMoiNgay, GiaTri = "2000", MoTa = "QD05: Phí trả trễ mỗi cuốn mỗi ngày (đồng)" },
            new CauHinh { MaKhoa = CauHinhKeys.SoDatTruocToiDa, GiaTri = "3", MoTa = "QD09: Số đặt trước đang hoạt động tối đa mỗi bạn đọc" },
            new CauHinh { MaKhoa = CauHinhKeys.SoNgayGiuDatTruoc, GiaTri = "3", MoTa = "QD09: Số ngày giữ sách cho người đặt trước" },
            new CauHinh { MaKhoa = CauHinhKeys.SoNgayNhanYeuCauMuon, GiaTri = "2", MoTa = "QD10: Số ngày để nhận sách theo yêu cầu mượn trực tuyến" });
    }
}

