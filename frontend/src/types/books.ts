import type { TrangThaiBanSao } from '../utils/enums';
import type { PagingParams } from './api';

export type BookSort = 'newest' | 'title' | 'popular';

export interface BookSearchParams extends PagingParams {
  keyword?: string;
  authorId?: number;
  categoryId?: number;
  publisherId?: number;
  year?: number;
  available?: boolean;
  sort?: BookSort;
}

export interface BookListItem {
  maDauSach: number;
  isbn: string | null;
  tenSach: string;
  tacGias: string[];
  maTheLoai: number;
  tenTheLoai: string;
  maNXB: number | null;
  tenNXB: string | null;
  namXuatBan: number | null;
  giaBia: number;
  anhBia: string | null;
  soBanSanSang: number;
  tongSoBan: number;
}

export interface TopBook {
  sach: BookListItem;
  soLuotMuon: number;
}

export interface TacGiaTomTat {
  maTacGia: number;
  tenTacGia: string;
}

export interface BookDetail {
  maDauSach: number;
  isbn: string | null;
  tenSach: string;
  tacGias: TacGiaTomTat[];
  maTheLoai: number;
  tenTheLoai: string;
  maNXB: number | null;
  tenNXB: string | null;
  namXuatBan: number | null;
  soTrang: number | null;
  ngonNgu: string | null;
  giaBia: number;
  anhBia: string | null;
  moTa: string | null;
  ngayTao: string;
  soBanSanSang: number;
  tongSoBan: number;
  soNguoiDangCho: number;
}

export interface LuuDauSachRequest {
  isbn?: string | null;
  tenSach: string;
  maTheLoai: number;
  maNXB?: number | null;
  namXuatBan?: number | null;
  soTrang?: number | null;
  ngonNgu?: string | null;
  giaBia: number;
  moTa?: string | null;
  maTacGias: number[];
}

export interface XoaDauSachResult {
  xoaCung: boolean;
}

export interface AnhBiaResult {
  anhBia: string;
}

export interface BanSao {
  maBanSao: number;
  maCaBiet: string;
  maDauSach: number;
  tenSach: string;
  viTriKe: string | null;
  trangThai: TrangThaiBanSao;
  ngayNhap: string;
  ghiChu: string | null;
}

export interface TaoBanSaoRequest {
  soLuong: number;
  viTriKe?: string | null;
  ngayNhap?: string | null;
}

export interface CapNhatBanSaoRequest {
  viTriKe?: string | null;
  ghiChu?: string | null;
  trangThai: TrangThaiBanSao;
}
