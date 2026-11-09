import type { PagedResult } from '../types/api';
import type { LuuBanDocRequest, ReaderDetail, ReaderListItem, ReaderParams, TheThuVien } from '../types/readers';
import { http } from './http';

export const readersApi = {
  list: (params: ReaderParams) => http.get<PagedResult<ReaderListItem>>('/readers', { params }),
  get: (id: number) => http.get<ReaderDetail>(`/readers/${id}`),
  create: (body: LuuBanDocRequest) => http.post<ReaderDetail>('/readers', body),
  update: (id: number, body: LuuBanDocRequest) => http.put<ReaderDetail>(`/readers/${id}`, body),
  issueCard: (id: number) => http.post<TheThuVien>(`/readers/${id}/cards`),
  renewCard: (maThe: number) => http.put<TheThuVien>(`/cards/${maThe}/renew`),
  lockCard: (maThe: number, lyDo: string) => http.put<TheThuVien>(`/cards/${maThe}/lock`, { lyDo }),
  unlockCard: (maThe: number) => http.put<TheThuVien>(`/cards/${maThe}/unlock`),
};
