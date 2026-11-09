import type { PagedResult } from '../types/api';
import type {
  AnhBiaResult,
  BanSao,
  BookDetail,
  BookListItem,
  BookSearchParams,
  CapNhatBanSaoRequest,
  LuuDauSachRequest,
  TaoBanSaoRequest,
  TopBook,
  XoaDauSachResult,
} from '../types/books';
import { http } from './http';

export const booksApi = {
  search: (params: BookSearchParams) => http.get<PagedResult<BookListItem>>('/books', { params }),
  top: (top: number) => http.get<TopBook[]>('/books/top', { params: { top } }),
  get: (id: number) => http.get<BookDetail>(`/books/${id}`),
  create: (body: LuuDauSachRequest) => http.post<BookDetail>('/books', body),
  update: (id: number, body: LuuDauSachRequest) => http.put<BookDetail>(`/books/${id}`, body),
  remove: (id: number) => http.delete<XoaDauSachResult>(`/books/${id}`),
  uploadCover: (id: number, file: File) => {
    const form = new FormData();
    form.append('file', file);
    return http.post<AnhBiaResult>(`/books/${id}/cover`, form);
  },
  listCopies: (id: number) => http.get<BanSao[]>(`/books/${id}/copies`),
  createCopies: (id: number, body: TaoBanSaoRequest) => http.post<BanSao[]>(`/books/${id}/copies`, body),
};

export const copiesApi = {
  getByCode: (maCaBiet: string) => http.get<BanSao>(`/copies/by-code/${encodeURIComponent(maCaBiet)}`),
  update: (id: number, body: CapNhatBanSaoRequest) => http.put<BanSao>(`/copies/${id}`, body),
};
