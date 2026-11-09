import type { GioiTinh, LoaiBanDoc, LoaiPhi, TrangThaiChiTietMuon, TrangThaiThe } from '../utils/enums';
import type { PagingParams } from './api';

export interface ReaderParams extends PagingParams {
  keyword?: string;
  loaiBanDoc?: LoaiBanDoc;
}

export interface TheThuVien {
  maThe: number;
  maBanDoc: number;
  soThe: string;
  ngayCap: string;
  ngayHetHan: string;
  trangThai: TrangThaiThe;
  lyDoKhoa: string | null;
}

export interface ReaderListItem {
  maBanDoc: number;
  hoTen: string;
  loaiBanDoc: LoaiBanDoc;
  soGiayTo: string;
  email: string | null;
  soDienThoai: string | null;
  coTaiKhoan: boolean;
  the: TheThuVien | null;
}

export interface SachBanDocDangMuon {
  maChiTiet: number;
  maCaBiet: string;
  tenSach: string;
  hanTra: string;
  trangThai: TrangThaiChiTietMuon;
}

export interface PhiChuaTra {
  maKhoanPhi: number;
  loaiPhi: LoaiPhi;
  soTien: number;
  ngayLap: string;
}

export interface ReaderDetail {
  maBanDoc: number;
  hoTen: string;
  ngaySinh: string | null;
  gioiTinh: GioiTinh | null;
  loaiBanDoc: LoaiBanDoc;
  soGiayTo: string;
  email: string | null;
  soDienThoai: string | null;
  diaChi: string | null;
  ngayTao: string;
  coTaiKhoan: boolean;
  the: TheThuVien | null;
  dangMuon: SachBanDocDangMuon[];
  phiChuaTra: PhiChuaTra[];
  tongPhiChuaTra: number;
}

export interface LuuBanDocRequest {
  hoTen: string;
  ngaySinh?: string | null;
  gioiTinh?: GioiTinh | null;
  loaiBanDoc: LoaiBanDoc;
  soGiayTo: string;
  email?: string | null;
  soDienThoai?: string | null;
  diaChi?: string | null;
}

export interface KhoaTheRequest {
  lyDo: string;
}
