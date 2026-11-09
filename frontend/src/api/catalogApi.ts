import type { PagedResult } from '../types/api';
import type {
  CatalogParams,
  LuuNhaXuatBanRequest,
  LuuTacGiaRequest,
  LuuTheLoaiRequest,
  NhaXuatBan,
  TacGia,
  TheLoai,
} from '../types/catalog';
import { http } from './http';

function crud<TItem, TBody>(path: string) {
  return {
    list: (params: CatalogParams) => http.get<PagedResult<TItem>>(path, { params }),
    create: (body: TBody) => http.post<TItem>(path, body),
    update: (id: number, body: TBody) => http.put<TItem>(`${path}/${id}`, body),
    remove: (id: number) => http.delete<void>(`${path}/${id}`),
  };
}

export const authorsApi = crud<TacGia, LuuTacGiaRequest>('/authors');
export const categoriesApi = crud<TheLoai, LuuTheLoaiRequest>('/categories');
export const publishersApi = crud<NhaXuatBan, LuuNhaXuatBanRequest>('/publishers');
