import type { KetQuaKiemKe, LoaiPhi, TrangThaiBanSao, TrangThaiKiemKe } from '../utils/enums';
import type { PagedResult, PagingParams } from './api';

// ---- Kiểm kê ----
export interface TaoDotKiemKeRequest {
  tenDot: string;
  phamVi?: string | null;
}

export interface QuetKiemKeRequest {
  maCaBiet: string;
  ketQua?: KetQuaKiemKe | null;
  ghiChu?: string | null;
}

export interface HoanTatKiemKeRequest {
  apDungThayDoi: boolean;
}

export interface DotKiemKe {
  maDotKiemKe: number;
  tenDot: string;
  phamVi: string | null;
  ngayBatDau: string;
  ngayKetThuc: string | null;
  trangThai: TrangThaiKiemKe;
  maNguoiTao: number;
  tenNguoiTao: string;
  tongSoCanKiem: number;
  soDaQuet: number;
  soCoMat: number;
  soHuHong: number;
  soThieu: number;
  soThua: number;
}

export interface ChiTietKiemKe {
  maBanSao: number;
  maCaBiet: string;
  maDauSach: number;
  tenSach: string;
  viTriKe: string | null;
  trangThaiHeThong: TrangThaiBanSao;
  trangThaiHienTai: TrangThaiBanSao;
  ketQua: KetQuaKiemKe | null;
  thoiGianQuet: string | null;
  ghiChu: string | null;
}

export interface DotKiemKeChiTiet {
  dot: DotKiemKe;
  chiTiets: PagedResult<ChiTietKiemKe>;
}

export interface KetQuaQuetKiemKe {
  chiTiet: ChiTietKiemKe;
  dot: DotKiemKe;
}

export interface KetQuaHoanTatKiemKe {
  dot: DotKiemKe;
  apDungThayDoi: boolean;
  soChuyenMat: number;
  soChuyenHuHong: number;
  soBoQua: number;
  soLuotGiuBiThuHoi: number;
}

// ---- Thống kê ----
export interface ReportRangeParams {
  from?: string;
  to?: string;
}

export type ReportGroupBy = 'day' | 'month';
export type ReportExportType = 'loans' | 'top-books' | 'overdue' | 'fees';

export interface LuotMuonTheoKy {
  ky: string;
  soLuot: number;
}

export interface BaoCaoSachMuonNhieu {
  maDauSach: number;
  tenSach: string;
  isbn: string | null;
  tenTheLoai: string;
  soLuotMuon: number;
}

export interface BaoCaoQuaHan {
  maChiTiet: number;
  maPhieuMuon: number;
  maCaBiet: string;
  maDauSach: number;
  tenSach: string;
  maBanDoc: number;
  hoTenBanDoc: string;
  soThe: string;
  soDienThoai: string | null;
  ngayMuon: string;
  hanTra: string;
  soNgayTre: number;
  phiTreHanDuKien: number;
}

export interface BaoCaoPhiTheoLoai {
  loaiPhi: LoaiPhi;
  daThu: number;
  chuaThu: number;
  mien: number;
}

export interface BaoCaoPhi {
  theoLoai: BaoCaoPhiTheoLoai[];
  tongDaThu: number;
  tongChuaThu: number;
  tongMien: number;
}

export interface Dashboard {
  tongDauSach: number;
  tongBanSao: number;
  tongBanDoc: number;
  soPhieuDangMuon: number;
  soCuonQuaHan: number;
  phiChuaThu: number;
  luotMuon30Ngay: LuotMuonTheoKy[];
}

// ---- Quản trị ----
export interface UserParams extends PagingParams {
  keyword?: string;
  role?: string;
}

export interface User {
  maNguoiDung: number;
  tenDangNhap: string;
  hoTen: string;
  email: string;
  soDienThoai: string | null;
  roles: string[];
  hoatDong: boolean;
  khoaDen: string | null;
  ngayTao: string;
}

export interface CreateUserRequest {
  tenDangNhap: string;
  email: string;
  hoTen: string;
  matKhau: string;
}

export interface UpdateRolesRequest {
  roles: string[];
}

export interface ResetUserPasswordRequest {
  matKhauMoi: string;
}

export interface QuyDinh {
  soThangHieuLucThe: number;
  soCuonToiDa: number;
  soNgayMuon: number;
  soLanGiaHanToiDa: number;
  soNgayGiaHan: number;
  phiTreHanMoiNgay: number;
  soDatTruocToiDa: number;
  soNgayGiuDatTruoc: number;
  soNgayNhanYeuCauMuon: number;
}
