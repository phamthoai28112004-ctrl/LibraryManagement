import axios, { type AxiosError, type AxiosRequestConfig, type AxiosResponse } from 'axios';
import type { ApiErrorItem, ApiResponse } from '../types/api';
import { clearSession, getToken } from '../utils/session';

/** Lỗi đã chuẩn hóa từ ApiResponse của backend. */
export class ApiError extends Error {
  readonly status?: number;
  readonly errors: ApiErrorItem[];

  constructor(message: string, errors: ApiErrorItem[] = [], status?: number) {
    super(message);
    this.name = 'ApiError';
    this.errors = errors;
    this.status = status;
  }

  /** Các lý do chi tiết, bỏ dòng trùng với thông báo chính. */
  get reasons(): string[] {
    return this.errors.map((e) => e.message).filter((m) => m !== this.message);
  }
}

const instance = axios.create({ baseURL: '/api' });

instance.interceptors.request.use((config) => {
  const token = getToken();
  if (token) config.headers.Authorization = `Bearer ${token}`;
  return config;
});

function fallbackMessage(status?: number): string {
  if (status === undefined) return 'Không kết nối được máy chủ. Vui lòng kiểm tra mạng và thử lại.';
  if (status === 401) return 'Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.';
  if (status === 403) return 'Bạn không có quyền thực hiện thao tác này.';
  if (status === 404) return 'Không tìm thấy dữ liệu.';
  if (status === 429) return 'Bạn thao tác quá nhanh. Vui lòng thử lại sau ít phút.';
  return 'Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau.';
}

async function readBody(error: AxiosError): Promise<Partial<ApiResponse<unknown>> | undefined> {
  const data = error.response?.data;
  if (data instanceof Blob) {
    // Tải file (responseType blob): lỗi vẫn là JSON nhưng nằm trong Blob.
    try {
      return JSON.parse(await data.text()) as Partial<ApiResponse<unknown>>;
    } catch {
      return undefined;
    }
  }
  return data && typeof data === 'object' ? (data as Partial<ApiResponse<unknown>>) : undefined;
}

function redirectToLogin(): void {
  const { pathname, search } = window.location;
  if (pathname === '/login') return;
  window.location.assign(`/login?redirect=${encodeURIComponent(pathname + search)}`);
}

instance.interceptors.response.use(undefined, async (error: AxiosError) => {
  const status = error.response?.status;
  if (status === 401) {
    clearSession();
    redirectToLogin();
  }
  const body = await readBody(error);
  throw new ApiError(body?.message || fallbackMessage(status), body?.errors ?? [], status);
});

const unwrap = <T>(response: AxiosResponse<ApiResponse<T>>): T => response.data.data as T;

export const http = {
  get: <T>(url: string, config?: AxiosRequestConfig) => instance.get<ApiResponse<T>>(url, config).then(unwrap),
  post: <T>(url: string, body?: unknown, config?: AxiosRequestConfig) =>
    instance.post<ApiResponse<T>>(url, body, config).then(unwrap),
  put: <T>(url: string, body?: unknown, config?: AxiosRequestConfig) =>
    instance.put<ApiResponse<T>>(url, body, config).then(unwrap),
  delete: <T>(url: string, config?: AxiosRequestConfig) => instance.delete<ApiResponse<T>>(url, config).then(unwrap),

  /** Tải file có xác thực; trả về nội dung và tên file từ Content-Disposition. */
  download: async (url: string, config?: AxiosRequestConfig): Promise<{ blob: Blob; fileName?: string }> => {
    const response = await instance.get<Blob>(url, { ...config, responseType: 'blob' });
    const disposition = String(response.headers['content-disposition'] ?? '');
    const encoded = /filename\*=UTF-8''([^;]+)/i.exec(disposition)?.[1];
    const plain = /filename="?([^";]+)"?/i.exec(disposition)?.[1];
    return { blob: response.data, fileName: encoded ? decodeURIComponent(encoded) : plain };
  },
};
