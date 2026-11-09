import type { PagedResult, PagingParams } from '../types/api';
import type { DatTruoc, KetQuaDatTruoc, ReservationParams } from '../types/circulation';
import { http } from './http';

export const reservationsApi = {
  create: (maDauSach: number) => http.post<KetQuaDatTruoc>('/reservations', { maDauSach }),
  listMine: (params: PagingParams) => http.get<PagedResult<DatTruoc>>('/reservations/me', { params }),
  list: (params: ReservationParams) => http.get<PagedResult<DatTruoc>>('/reservations', { params }),
  cancel: (id: number) => http.delete<void>(`/reservations/${id}`),
};
