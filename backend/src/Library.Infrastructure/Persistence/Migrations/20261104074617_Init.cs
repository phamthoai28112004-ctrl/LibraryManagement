using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Library.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Init : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CauHinh",
                columns: table => new
                {
                    MaKhoa = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    GiaTri = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MoTa = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CauHinh", x => x.MaKhoa);
                });

            migrationBuilder.CreateTable(
                name: "NguoiDung",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    HoTen = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    AnhDaiDien = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: true),
                    HoatDong = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NguoiDung", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NhaXuatBan",
                columns: table => new
                {
                    MaNXB = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenNXB = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DiaChi = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    SoDienThoai = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: true),
                    Email = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NhaXuatBan", x => x.MaNXB);
                });

            migrationBuilder.CreateTable(
                name: "TacGia",
                columns: table => new
                {
                    MaTacGia = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenTacGia = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    NamSinh = table.Column<short>(type: "smallint", nullable: true),
                    QuocTich = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    TieuSu = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TacGia", x => x.MaTacGia);
                });

            migrationBuilder.CreateTable(
                name: "TheLoai",
                columns: table => new
                {
                    MaTheLoai = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenTheLoai = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MoTa = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TheLoai", x => x.MaTheLoai);
                });

            migrationBuilder.CreateTable(
                name: "VaiTro",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VaiTro", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BanDoc",
                columns: table => new
                {
                    MaBanDoc = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaNguoiDung = table.Column<int>(type: "int", nullable: true),
                    HoTen = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    NgaySinh = table.Column<DateOnly>(type: "date", nullable: true),
                    GioiTinh = table.Column<byte>(type: "tinyint", nullable: true),
                    LoaiBanDoc = table.Column<byte>(type: "tinyint", nullable: false),
                    SoGiayTo = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Email = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: true),
                    SoDienThoai = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: true),
                    DiaChi = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BanDoc", x => x.MaBanDoc);
                    table.ForeignKey(
                        name: "FK_BanDoc_NguoiDung_MaNguoiDung",
                        column: x => x.MaNguoiDung,
                        principalTable: "NguoiDung",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DotKiemKe",
                columns: table => new
                {
                    MaDotKiemKe = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenDot = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    PhamVi = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    NgayBatDau = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NgayKetThuc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TrangThai = table.Column<byte>(type: "tinyint", nullable: false),
                    MaNguoiTao = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DotKiemKe", x => x.MaDotKiemKe);
                    table.ForeignKey(
                        name: "FK_DotKiemKe_NguoiDung_MaNguoiTao",
                        column: x => x.MaNguoiTao,
                        principalTable: "NguoiDung",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NguoiDung_Claims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NguoiDung_Claims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NguoiDung_Claims_NguoiDung_UserId",
                        column: x => x.UserId,
                        principalTable: "NguoiDung",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NguoiDung_Logins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NguoiDung_Logins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_NguoiDung_Logins_NguoiDung_UserId",
                        column: x => x.UserId,
                        principalTable: "NguoiDung",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NguoiDung_Tokens",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NguoiDung_Tokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_NguoiDung_Tokens_NguoiDung_UserId",
                        column: x => x.UserId,
                        principalTable: "NguoiDung",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NhatKy",
                columns: table => new
                {
                    MaNhatKy = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaNguoiDung = table.Column<int>(type: "int", nullable: true),
                    HanhDong = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    DoiTuong = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    MaDoiTuong = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                    ThoiGian = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ChiTiet = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NhatKy", x => x.MaNhatKy);
                    table.ForeignKey(
                        name: "FK_NhatKy_NguoiDung_MaNguoiDung",
                        column: x => x.MaNguoiDung,
                        principalTable: "NguoiDung",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ThongBao",
                columns: table => new
                {
                    MaThongBao = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaNguoiDung = table.Column<int>(type: "int", nullable: false),
                    TieuDe = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NoiDung = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    DaDoc = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThongBao", x => x.MaThongBao);
                    table.ForeignKey(
                        name: "FK_ThongBao_NguoiDung_MaNguoiDung",
                        column: x => x.MaNguoiDung,
                        principalTable: "NguoiDung",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DauSach",
                columns: table => new
                {
                    MaDauSach = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ISBN = table.Column<string>(type: "varchar(17)", unicode: false, maxLength: 17, nullable: true),
                    TenSach = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    MaTheLoai = table.Column<int>(type: "int", nullable: false),
                    MaNXB = table.Column<int>(type: "int", nullable: true),
                    NamXuatBan = table.Column<short>(type: "smallint", nullable: true),
                    SoTrang = table.Column<int>(type: "int", nullable: true),
                    NgonNgu = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    GiaBia = table.Column<decimal>(type: "decimal(12,0)", nullable: false),
                    AnhBia = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: true),
                    MoTa = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DaXoa = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DauSach", x => x.MaDauSach);
                    table.CheckConstraint("CK_DauSach_GiaBia", "[GiaBia] >= 0");
                    table.CheckConstraint("CK_DauSach_SoTrang", "[SoTrang] > 0");
                    table.ForeignKey(
                        name: "FK_DauSach_NhaXuatBan_MaNXB",
                        column: x => x.MaNXB,
                        principalTable: "NhaXuatBan",
                        principalColumn: "MaNXB",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DauSach_TheLoai_MaTheLoai",
                        column: x => x.MaTheLoai,
                        principalTable: "TheLoai",
                        principalColumn: "MaTheLoai",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NguoiDung_VaiTro",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false),
                    RoleId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NguoiDung_VaiTro", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_NguoiDung_VaiTro_NguoiDung_UserId",
                        column: x => x.UserId,
                        principalTable: "NguoiDung",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_NguoiDung_VaiTro_VaiTro_RoleId",
                        column: x => x.RoleId,
                        principalTable: "VaiTro",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NguoiDung_VaiTroClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<int>(type: "int", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NguoiDung_VaiTroClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NguoiDung_VaiTroClaims_VaiTro_RoleId",
                        column: x => x.RoleId,
                        principalTable: "VaiTro",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TheThuVien",
                columns: table => new
                {
                    MaThe = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SoThe = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    MaBanDoc = table.Column<int>(type: "int", nullable: false),
                    NgayCap = table.Column<DateOnly>(type: "date", nullable: false),
                    NgayHetHan = table.Column<DateOnly>(type: "date", nullable: false),
                    TrangThai = table.Column<byte>(type: "tinyint", nullable: false),
                    LyDoKhoa = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TheThuVien", x => x.MaThe);
                    table.CheckConstraint("CK_TheThuVien_NgayHetHan", "[NgayHetHan] > [NgayCap]");
                    table.ForeignKey(
                        name: "FK_TheThuVien_BanDoc_MaBanDoc",
                        column: x => x.MaBanDoc,
                        principalTable: "BanDoc",
                        principalColumn: "MaBanDoc",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BanSao",
                columns: table => new
                {
                    MaBanSao = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaCaBiet = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    MaDauSach = table.Column<int>(type: "int", nullable: false),
                    ViTriKe = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    TrangThai = table.Column<byte>(type: "tinyint", nullable: false),
                    NgayNhap = table.Column<DateOnly>(type: "date", nullable: false),
                    GhiChu = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BanSao", x => x.MaBanSao);
                    table.CheckConstraint("CK_BanSao_TrangThai", "[TrangThai] BETWEEN 0 AND 5");
                    table.ForeignKey(
                        name: "FK_BanSao_DauSach_MaDauSach",
                        column: x => x.MaDauSach,
                        principalTable: "DauSach",
                        principalColumn: "MaDauSach",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DauSach_TacGia",
                columns: table => new
                {
                    MaDauSach = table.Column<int>(type: "int", nullable: false),
                    MaTacGia = table.Column<int>(type: "int", nullable: false),
                    ThuTu = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)1)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DauSach_TacGia", x => new { x.MaDauSach, x.MaTacGia });
                    table.ForeignKey(
                        name: "FK_DauSach_TacGia_DauSach_MaDauSach",
                        column: x => x.MaDauSach,
                        principalTable: "DauSach",
                        principalColumn: "MaDauSach",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DauSach_TacGia_TacGia_MaTacGia",
                        column: x => x.MaTacGia,
                        principalTable: "TacGia",
                        principalColumn: "MaTacGia",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PhieuMuon",
                columns: table => new
                {
                    MaPhieuMuon = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaThe = table.Column<int>(type: "int", nullable: false),
                    MaThuThu = table.Column<int>(type: "int", nullable: false),
                    NgayMuon = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Nguon = table.Column<byte>(type: "tinyint", nullable: false),
                    TrangThai = table.Column<byte>(type: "tinyint", nullable: false),
                    GhiChu = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhieuMuon", x => x.MaPhieuMuon);
                    table.ForeignKey(
                        name: "FK_PhieuMuon_NguoiDung_MaThuThu",
                        column: x => x.MaThuThu,
                        principalTable: "NguoiDung",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PhieuMuon_TheThuVien_MaThe",
                        column: x => x.MaThe,
                        principalTable: "TheThuVien",
                        principalColumn: "MaThe",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ChiTietKiemKe",
                columns: table => new
                {
                    MaDotKiemKe = table.Column<int>(type: "int", nullable: false),
                    MaBanSao = table.Column<int>(type: "int", nullable: false),
                    TrangThaiHeThong = table.Column<byte>(type: "tinyint", nullable: false),
                    KetQua = table.Column<byte>(type: "tinyint", nullable: true),
                    ThoiGianQuet = table.Column<DateTime>(type: "datetime2", nullable: true),
                    GhiChu = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChiTietKiemKe", x => new { x.MaDotKiemKe, x.MaBanSao });
                    table.ForeignKey(
                        name: "FK_ChiTietKiemKe_BanSao_MaBanSao",
                        column: x => x.MaBanSao,
                        principalTable: "BanSao",
                        principalColumn: "MaBanSao",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ChiTietKiemKe_DotKiemKe_MaDotKiemKe",
                        column: x => x.MaDotKiemKe,
                        principalTable: "DotKiemKe",
                        principalColumn: "MaDotKiemKe",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DatTruoc",
                columns: table => new
                {
                    MaDatTruoc = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaBanDoc = table.Column<int>(type: "int", nullable: false),
                    MaDauSach = table.Column<int>(type: "int", nullable: false),
                    NgayDat = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MaBanSaoGiu = table.Column<int>(type: "int", nullable: true),
                    HanGiu = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TrangThai = table.Column<byte>(type: "tinyint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DatTruoc", x => x.MaDatTruoc);
                    table.ForeignKey(
                        name: "FK_DatTruoc_BanDoc_MaBanDoc",
                        column: x => x.MaBanDoc,
                        principalTable: "BanDoc",
                        principalColumn: "MaBanDoc",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DatTruoc_BanSao_MaBanSaoGiu",
                        column: x => x.MaBanSaoGiu,
                        principalTable: "BanSao",
                        principalColumn: "MaBanSao",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DatTruoc_DauSach_MaDauSach",
                        column: x => x.MaDauSach,
                        principalTable: "DauSach",
                        principalColumn: "MaDauSach",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ChiTietPhieuMuon",
                columns: table => new
                {
                    MaChiTiet = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaPhieuMuon = table.Column<int>(type: "int", nullable: false),
                    MaBanSao = table.Column<int>(type: "int", nullable: false),
                    HanTra = table.Column<DateOnly>(type: "date", nullable: false),
                    NgayTra = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SoLanGiaHan = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)0),
                    TrangThai = table.Column<byte>(type: "tinyint", nullable: false),
                    TinhTrangKhiTra = table.Column<byte>(type: "tinyint", nullable: true),
                    MaThuThuNhan = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChiTietPhieuMuon", x => x.MaChiTiet);
                    table.ForeignKey(
                        name: "FK_ChiTietPhieuMuon_BanSao_MaBanSao",
                        column: x => x.MaBanSao,
                        principalTable: "BanSao",
                        principalColumn: "MaBanSao",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ChiTietPhieuMuon_NguoiDung_MaThuThuNhan",
                        column: x => x.MaThuThuNhan,
                        principalTable: "NguoiDung",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ChiTietPhieuMuon_PhieuMuon_MaPhieuMuon",
                        column: x => x.MaPhieuMuon,
                        principalTable: "PhieuMuon",
                        principalColumn: "MaPhieuMuon",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "YeuCauMuon",
                columns: table => new
                {
                    MaYeuCau = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaBanDoc = table.Column<int>(type: "int", nullable: false),
                    MaBanSao = table.Column<int>(type: "int", nullable: false),
                    NgayYeuCau = table.Column<DateTime>(type: "datetime2", nullable: false),
                    HanNhan = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TrangThai = table.Column<byte>(type: "tinyint", nullable: false),
                    MaPhieuMuon = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YeuCauMuon", x => x.MaYeuCau);
                    table.ForeignKey(
                        name: "FK_YeuCauMuon_BanDoc_MaBanDoc",
                        column: x => x.MaBanDoc,
                        principalTable: "BanDoc",
                        principalColumn: "MaBanDoc",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_YeuCauMuon_BanSao_MaBanSao",
                        column: x => x.MaBanSao,
                        principalTable: "BanSao",
                        principalColumn: "MaBanSao",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_YeuCauMuon_PhieuMuon_MaPhieuMuon",
                        column: x => x.MaPhieuMuon,
                        principalTable: "PhieuMuon",
                        principalColumn: "MaPhieuMuon",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GiaHan",
                columns: table => new
                {
                    MaGiaHan = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaChiTiet = table.Column<int>(type: "int", nullable: false),
                    NgayGiaHan = table.Column<DateTime>(type: "datetime2", nullable: false),
                    HanTraCu = table.Column<DateOnly>(type: "date", nullable: false),
                    HanTraMoi = table.Column<DateOnly>(type: "date", nullable: false),
                    MaNguoiThucHien = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GiaHan", x => x.MaGiaHan);
                    table.CheckConstraint("CK_GiaHan_HanTraMoi", "[HanTraMoi] > [HanTraCu]");
                    table.ForeignKey(
                        name: "FK_GiaHan_ChiTietPhieuMuon_MaChiTiet",
                        column: x => x.MaChiTiet,
                        principalTable: "ChiTietPhieuMuon",
                        principalColumn: "MaChiTiet",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GiaHan_NguoiDung_MaNguoiThucHien",
                        column: x => x.MaNguoiThucHien,
                        principalTable: "NguoiDung",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "KhoanPhi",
                columns: table => new
                {
                    MaKhoanPhi = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaBanDoc = table.Column<int>(type: "int", nullable: false),
                    MaChiTiet = table.Column<int>(type: "int", nullable: true),
                    LoaiPhi = table.Column<byte>(type: "tinyint", nullable: false),
                    SoTien = table.Column<decimal>(type: "decimal(12,0)", nullable: false),
                    NgayLap = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TrangThai = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)0),
                    NgayThanhToan = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MaThuThuThu = table.Column<int>(type: "int", nullable: true),
                    GhiChu = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KhoanPhi", x => x.MaKhoanPhi);
                    table.CheckConstraint("CK_KhoanPhi_SoTien", "[SoTien] > 0");
                    table.ForeignKey(
                        name: "FK_KhoanPhi_BanDoc_MaBanDoc",
                        column: x => x.MaBanDoc,
                        principalTable: "BanDoc",
                        principalColumn: "MaBanDoc",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_KhoanPhi_ChiTietPhieuMuon_MaChiTiet",
                        column: x => x.MaChiTiet,
                        principalTable: "ChiTietPhieuMuon",
                        principalColumn: "MaChiTiet",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_KhoanPhi_NguoiDung_MaThuThuThu",
                        column: x => x.MaThuThuThu,
                        principalTable: "NguoiDung",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "CauHinh",
                columns: new[] { "MaKhoa", "GiaTri", "MoTa" },
                values: new object[,]
                {
                    { "PhiTreHanMoiNgay", "2000", "QD05: Phí trả trễ mỗi cuốn mỗi ngày (đồng)" },
                    { "SoCuonToiDa", "5", "QD02: Số cuốn mượn đồng thời tối đa" },
                    { "SoDatTruocToiDa", "3", "QD09: Số đặt trước đang hoạt động tối đa mỗi bạn đọc" },
                    { "SoLanGiaHanToiDa", "1", "QD04: Số lần gia hạn tối đa mỗi cuốn" },
                    { "SoNgayGiaHan", "7", "QD04: Số ngày cộng thêm mỗi lần gia hạn" },
                    { "SoNgayGiuDatTruoc", "3", "QD09: Số ngày giữ sách cho người đặt trước" },
                    { "SoNgayMuon", "14", "QD03: Số ngày mượn mỗi lần" },
                    { "SoNgayNhanYeuCauMuon", "2", "QD10: Số ngày để nhận sách theo yêu cầu mượn trực tuyến" },
                    { "SoThangHieuLucThe", "12", "QD01: Số tháng hiệu lực của thẻ thư viện" }
                });

            migrationBuilder.InsertData(
                table: "VaiTro",
                columns: new[] { "Id", "ConcurrencyStamp", "Name", "NormalizedName" },
                values: new object[,]
                {
                    { 1, "6b0c1f5e-8d0a-4a53-9a0e-0000000000a1", "Admin", "ADMIN" },
                    { 2, "6b0c1f5e-8d0a-4a53-9a0e-0000000000a2", "ThuThu", "THUTHU" },
                    { 3, "6b0c1f5e-8d0a-4a53-9a0e-0000000000a3", "BanDoc", "BANDOC" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_BanDoc_MaNguoiDung",
                table: "BanDoc",
                column: "MaNguoiDung",
                unique: true,
                filter: "[MaNguoiDung] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_BanDoc_SoGiayTo",
                table: "BanDoc",
                column: "SoGiayTo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BanSao_MaCaBiet",
                table: "BanSao",
                column: "MaCaBiet",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BanSao_MaDauSach_TrangThai",
                table: "BanSao",
                columns: new[] { "MaDauSach", "TrangThai" });

            migrationBuilder.CreateIndex(
                name: "IX_ChiTietKiemKe_MaBanSao",
                table: "ChiTietKiemKe",
                column: "MaBanSao");

            migrationBuilder.CreateIndex(
                name: "IX_ChiTietPhieuMuon_MaBanSao",
                table: "ChiTietPhieuMuon",
                column: "MaBanSao",
                unique: true,
                filter: "[TrangThai] IN (0, 1)");

            migrationBuilder.CreateIndex(
                name: "IX_ChiTietPhieuMuon_MaPhieuMuon",
                table: "ChiTietPhieuMuon",
                column: "MaPhieuMuon");

            migrationBuilder.CreateIndex(
                name: "IX_ChiTietPhieuMuon_MaThuThuNhan",
                table: "ChiTietPhieuMuon",
                column: "MaThuThuNhan");

            migrationBuilder.CreateIndex(
                name: "IX_ChiTietPhieuMuon_TrangThai_HanTra",
                table: "ChiTietPhieuMuon",
                columns: new[] { "TrangThai", "HanTra" });

            migrationBuilder.CreateIndex(
                name: "IX_DatTruoc_MaBanDoc",
                table: "DatTruoc",
                column: "MaBanDoc");

            migrationBuilder.CreateIndex(
                name: "IX_DatTruoc_MaBanSaoGiu",
                table: "DatTruoc",
                column: "MaBanSaoGiu");

            migrationBuilder.CreateIndex(
                name: "IX_DatTruoc_MaDauSach_TrangThai_NgayDat",
                table: "DatTruoc",
                columns: new[] { "MaDauSach", "TrangThai", "NgayDat" });

            migrationBuilder.CreateIndex(
                name: "IX_DauSach_ISBN",
                table: "DauSach",
                column: "ISBN",
                unique: true,
                filter: "[ISBN] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_DauSach_MaNXB",
                table: "DauSach",
                column: "MaNXB");

            migrationBuilder.CreateIndex(
                name: "IX_DauSach_MaTheLoai",
                table: "DauSach",
                column: "MaTheLoai");

            migrationBuilder.CreateIndex(
                name: "IX_DauSach_TenSach",
                table: "DauSach",
                column: "TenSach");

            migrationBuilder.CreateIndex(
                name: "IX_DauSach_TacGia_MaTacGia",
                table: "DauSach_TacGia",
                column: "MaTacGia");

            migrationBuilder.CreateIndex(
                name: "IX_DotKiemKe_MaNguoiTao",
                table: "DotKiemKe",
                column: "MaNguoiTao");

            migrationBuilder.CreateIndex(
                name: "IX_GiaHan_MaChiTiet",
                table: "GiaHan",
                column: "MaChiTiet");

            migrationBuilder.CreateIndex(
                name: "IX_GiaHan_MaNguoiThucHien",
                table: "GiaHan",
                column: "MaNguoiThucHien");

            migrationBuilder.CreateIndex(
                name: "IX_KhoanPhi_MaBanDoc",
                table: "KhoanPhi",
                column: "MaBanDoc");

            migrationBuilder.CreateIndex(
                name: "IX_KhoanPhi_MaChiTiet",
                table: "KhoanPhi",
                column: "MaChiTiet");

            migrationBuilder.CreateIndex(
                name: "IX_KhoanPhi_MaThuThuThu",
                table: "KhoanPhi",
                column: "MaThuThuThu");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "NguoiDung",
                column: "NormalizedEmail",
                unique: true,
                filter: "[NormalizedEmail] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "NguoiDung",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_NguoiDung_Claims_UserId",
                table: "NguoiDung_Claims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_NguoiDung_Logins_UserId",
                table: "NguoiDung_Logins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_NguoiDung_VaiTro_RoleId",
                table: "NguoiDung_VaiTro",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_NguoiDung_VaiTroClaims_RoleId",
                table: "NguoiDung_VaiTroClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_NhatKy_MaNguoiDung",
                table: "NhatKy",
                column: "MaNguoiDung");

            migrationBuilder.CreateIndex(
                name: "IX_NhaXuatBan_TenNXB",
                table: "NhaXuatBan",
                column: "TenNXB",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PhieuMuon_MaThe",
                table: "PhieuMuon",
                column: "MaThe");

            migrationBuilder.CreateIndex(
                name: "IX_PhieuMuon_MaThuThu",
                table: "PhieuMuon",
                column: "MaThuThu");

            migrationBuilder.CreateIndex(
                name: "IX_TheLoai_TenTheLoai",
                table: "TheLoai",
                column: "TenTheLoai",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TheThuVien_MaBanDoc",
                table: "TheThuVien",
                column: "MaBanDoc",
                unique: true,
                filter: "[TrangThai] <> 2");

            migrationBuilder.CreateIndex(
                name: "IX_TheThuVien_SoThe",
                table: "TheThuVien",
                column: "SoThe",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ThongBao_MaNguoiDung",
                table: "ThongBao",
                column: "MaNguoiDung");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "VaiTro",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_YeuCauMuon_MaBanDoc",
                table: "YeuCauMuon",
                column: "MaBanDoc");

            migrationBuilder.CreateIndex(
                name: "IX_YeuCauMuon_MaBanSao",
                table: "YeuCauMuon",
                column: "MaBanSao");

            migrationBuilder.CreateIndex(
                name: "IX_YeuCauMuon_MaPhieuMuon",
                table: "YeuCauMuon",
                column: "MaPhieuMuon");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CauHinh");

            migrationBuilder.DropTable(
                name: "ChiTietKiemKe");

            migrationBuilder.DropTable(
                name: "DatTruoc");

            migrationBuilder.DropTable(
                name: "DauSach_TacGia");

            migrationBuilder.DropTable(
                name: "GiaHan");

            migrationBuilder.DropTable(
                name: "KhoanPhi");

            migrationBuilder.DropTable(
                name: "NguoiDung_Claims");

            migrationBuilder.DropTable(
                name: "NguoiDung_Logins");

            migrationBuilder.DropTable(
                name: "NguoiDung_Tokens");

            migrationBuilder.DropTable(
                name: "NguoiDung_VaiTro");

            migrationBuilder.DropTable(
                name: "NguoiDung_VaiTroClaims");

            migrationBuilder.DropTable(
                name: "NhatKy");

            migrationBuilder.DropTable(
                name: "ThongBao");

            migrationBuilder.DropTable(
                name: "YeuCauMuon");

            migrationBuilder.DropTable(
                name: "DotKiemKe");

            migrationBuilder.DropTable(
                name: "TacGia");

            migrationBuilder.DropTable(
                name: "ChiTietPhieuMuon");

            migrationBuilder.DropTable(
                name: "VaiTro");

            migrationBuilder.DropTable(
                name: "BanSao");

            migrationBuilder.DropTable(
                name: "PhieuMuon");

            migrationBuilder.DropTable(
                name: "DauSach");

            migrationBuilder.DropTable(
                name: "TheThuVien");

            migrationBuilder.DropTable(
                name: "NhaXuatBan");

            migrationBuilder.DropTable(
                name: "TheLoai");

            migrationBuilder.DropTable(
                name: "BanDoc");

            migrationBuilder.DropTable(
                name: "NguoiDung");
        }
    }
}
