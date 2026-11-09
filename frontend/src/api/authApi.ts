import type {
  ChangePasswordRequest,
  ForgotPasswordRequest,
  LoginRequest,
  LoginResponse,
  RegisterRequest,
  ResetPasswordRequest,
  UserInfo,
} from '../types/auth';
import { http } from './http';

export const authApi = {
  login: (body: LoginRequest) => http.post<LoginResponse>('/auth/login', body),
  register: (body: RegisterRequest) => http.post<UserInfo>('/auth/register', body),
  forgotPassword: (body: ForgotPasswordRequest) => http.post<void>('/auth/forgot-password', body),
  resetPassword: (body: ResetPasswordRequest) => http.post<void>('/auth/reset-password', body),
  changePassword: (body: ChangePasswordRequest) => http.put<void>('/auth/change-password', body),
};
