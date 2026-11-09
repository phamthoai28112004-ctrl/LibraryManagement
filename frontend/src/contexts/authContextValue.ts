import { createContext } from 'react';
import type { LoginResponse, UserInfo } from '../types/auth';

export interface AuthContextValue {
  user: UserInfo | null;
  isAuthenticated: boolean;
  isAdmin: boolean;
  /** Thủ thư hoặc Admin. */
  isStaff: boolean;
  isReader: boolean;
  hasRole: (role: string) => boolean;
  login: (data: LoginResponse) => void;
  logout: () => void;
  /** Cập nhật tên hiển thị sau khi sửa hồ sơ. */
  updateDisplayName: (hoTen: string) => void;
}

export const AuthContext = createContext<AuthContextValue | null>(null);
