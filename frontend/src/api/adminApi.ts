import type { PagedResult } from '../types/api';
import type { CreateUserRequest, QuyDinh, User, UserParams } from '../types/management';
import { http } from './http';

export const usersApi = {
  list: (params: UserParams) => http.get<PagedResult<User>>('/users', { params }),
  create: (body: CreateUserRequest) => http.post<User>('/users', body),
  updateRoles: (id: number, roles: string[]) => http.put<User>(`/users/${id}/roles`, { roles }),
  lock: (id: number) => http.put<void>(`/users/${id}/lock`),
  unlock: (id: number) => http.put<void>(`/users/${id}/unlock`),
  resetPassword: (id: number, matKhauMoi: string) => http.put<void>(`/users/${id}/reset-password`, { matKhauMoi }),
};

export const settingsApi = {
  get: () => http.get<QuyDinh>('/settings'),
  update: (body: QuyDinh) => http.put<QuyDinh>('/settings', body),
};
