import type { PagedResult, PagingParams } from '../types/api';
import type { Profile, UpdateProfileRequest } from '../types/auth';
import type { DanhSachThongBao, KhoanPhi } from '../types/circulation';
import type { LichSuMuon, SachDangMuon } from '../types/loans';
import { http } from './http';

export const meApi = {
  profile: () => http.get<Profile>('/me'),
  updateProfile: (body: UpdateProfileRequest) => http.put<Profile>('/me', body),
  loans: () => http.get<SachDangMuon[]>('/me/loans'),
  history: (params: PagingParams) => http.get<PagedResult<LichSuMuon>>('/me/history', { params }),
  fees: (params: PagingParams) => http.get<PagedResult<KhoanPhi>>('/me/fees', { params }),
  notifications: (params: PagingParams) => http.get<DanhSachThongBao>('/me/notifications', { params }),
  markNotificationRead: (id: number) => http.put<void>(`/me/notifications/${id}/read`),
  markAllNotificationsRead: () => http.put<void>('/me/notifications/read-all'),
};
