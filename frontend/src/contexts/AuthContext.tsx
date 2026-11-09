import { useQueryClient } from '@tanstack/react-query';
import { useCallback, useMemo, useState, type PropsWithChildren } from 'react';
import type { LoginResponse } from '../types/auth';
import { Role } from '../utils/enums';
import { clearSession, loadSession, saveSession, type Session } from '../utils/session';
import { AuthContext, type AuthContextValue } from './authContextValue';

export function AuthProvider({ children }: PropsWithChildren) {
  const queryClient = useQueryClient();
  const [session, setSession] = useState<Session | null>(() => loadSession());

  const login = useCallback(
    (data: LoginResponse) => {
      // Xóa cache để không lộ dữ liệu của tài khoản đăng nhập trước đó.
      queryClient.clear();
      setSession(saveSession(data));
    },
    [queryClient],
  );

  const logout = useCallback(() => {
    clearSession();
    // Tải lại trang thay vì đổi state: xóa sạch dữ liệu phiên cũ và ProtectedRoute không kịp chuyển sang /login.
    window.location.assign('/');
  }, []);

  const updateDisplayName = useCallback((hoTen: string) => {
    const current = loadSession();
    if (!current) return;
    setSession(saveSession({ ...current, user: { ...current.user, hoTen } }));
  }, []);

  const value = useMemo<AuthContextValue>(() => {
    const roles = session?.user.roles ?? [];
    const isAdmin = roles.includes(Role.Admin);
    return {
      user: session?.user ?? null,
      isAuthenticated: session !== null,
      isAdmin,
      isStaff: isAdmin || roles.includes(Role.ThuThu),
      isReader: roles.includes(Role.BanDoc),
      hasRole: (role) => roles.includes(role),
      login,
      logout,
      updateDisplayName,
    };
  }, [session, login, logout, updateDisplayName]);

  return <AuthContext value={value}>{children}</AuthContext>;
}
