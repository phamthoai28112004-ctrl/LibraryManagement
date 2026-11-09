import type { LoginResponse, UserInfo } from '../types/auth';

const STORAGE_KEY = 'library.session';

export interface Session {
  token: string;
  expiresAt: string;
  user: UserInfo;
}

function isExpired(session: Session): boolean {
  return new Date(session.expiresAt).getTime() <= Date.now();
}

/** Đọc phiên đăng nhập đã lưu; phiên hỏng hoặc hết hạn coi như chưa đăng nhập. */
export function loadSession(): Session | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (!raw) return null;
    const session = JSON.parse(raw) as Session;
    if (!session.token || isExpired(session)) {
      localStorage.removeItem(STORAGE_KEY);
      return null;
    }
    return session;
  } catch {
    return null;
  }
}

export function saveSession(data: LoginResponse): Session {
  const session: Session = { token: data.token, expiresAt: data.expiresAt, user: data.user };
  localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
  return session;
}

export function clearSession(): void {
  localStorage.removeItem(STORAGE_KEY);
}

export function getToken(): string | null {
  return loadSession()?.token ?? null;
}
