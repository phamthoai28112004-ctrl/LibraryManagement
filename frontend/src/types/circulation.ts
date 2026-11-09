import type {
  LoaiPhi,
  TrangThaiDatTruoc,
  TrangThaiPhi,
  TrangThaiYeuCauMuon,
} from '../utils/enums';
import type { PagedResult, PagingParams } from './api';

// ---- Phí ----
export interface FeeParams extends PagingParams {
  trangThai?: TrangThaiPhi;
  maBanDoc?: number;
  loaiPhi?: LoaiPhi;
}

export interface KhoanPhi {
  maKhoanPhi: number;
  maBanDoc: number;
  hoTenBanDoc: string;
  maChiTiet: number | null;
  maCaBiet: string | null;
  tenSach: string | null;
  loaiPhi: LoaiPhi;
  soTien: number;
  ngayLap: string;
  trangThai: TrangThaiPhi;
  ngayThanhToan: string | null;
  ghiChu: string | null;
}

export interface MienPhiRequest {
  lyDo: string;
}

// ---- Đặt trước ----
export interface ReservationParams extends PagingParams {
  trangThai?: TrangThaiDatTruoc;
  maDauSach?: number;
}

export interface DatTruoc {
  maDatTruoc: number;
  maBanDoc: number;
  hoTenBanDoc: string;
  maDauSach: number;
  tenSach: string;
  ngayDat: string;
  maBanSaoGiu: number | null;
  maCaBietGiu: string | null;
  hanGiu: string | null;
  trangThai: TrangThaiDatTruoc;
  viTri: number | null;
}

export interface KetQuaDatTruoc {
  datTruoc: DatTruoc;
  viTri: number;
}

// ---- Yêu cầu mượn trực tuyến ----
export interface BorrowRequestParams extends PagingParams {
  trangThai?: TrangThaiYeuCauMuon;
}

export interface YeuCauMuon {
  maYeuCau: number;
  maBanDoc: number;
  hoTenBanDoc: string;
  maBanSao: number;
  maCaBiet: string;
  maDauSach: number;
  tenSach: string;
  ngayYeuCau: string;
  hanNhan: string;
  trangThai: TrangThaiYeuCauMuon;
  maPhieuMuon: number | null;
}

// ---- Thông báo ----
export interface ThongBao {
  maThongBao: number;
  tieuDe: string;
  noiDung: string;
  daDoc: boolean;
  ngayTao: string;
}

export interface DanhSachThongBao extends PagedResult<ThongBao> {
  soChuaDoc: number;
}
