import type { FormRule } from 'antd';

// Khớp FluentValidation phía backend để báo lỗi sớm; backend vẫn là nơi kiểm tra cuối cùng.

export const required = (message: string): FormRule => ({ required: true, whitespace: true, message });

export const requiredValue = (message: string): FormRule => ({ required: true, message });

export const passwordRules: FormRule[] = [
  { required: true, message: 'Vui lòng nhập mật khẩu.' },
  { min: 8, message: 'Mật khẩu phải có ít nhất 8 ký tự.' },
  { max: 100, message: 'Mật khẩu tối đa 100 ký tự.' },
  { pattern: /[A-Z]/, message: 'Mật khẩu phải có ít nhất một chữ hoa.' },
  { pattern: /[a-z]/, message: 'Mật khẩu phải có ít nhất một chữ thường.' },
  { pattern: /[0-9]/, message: 'Mật khẩu phải có ít nhất một chữ số.' },
];

export const usernameRules: FormRule[] = [
  { required: true, message: 'Vui lòng nhập tên đăng nhập.' },
  { min: 3, max: 50, message: 'Tên đăng nhập từ 3 đến 50 ký tự.' },
  { pattern: /^[A-Za-z0-9._-]+$/, message: 'Chỉ gồm chữ không dấu, số, dấu chấm, gạch dưới, gạch ngang.' },
];

export const emailRules: FormRule[] = [
  { required: true, message: 'Vui lòng nhập email.' },
  { type: 'email', message: 'Email không đúng định dạng.' },
  { max: 100, message: 'Email tối đa 100 ký tự.' },
];

export const optionalEmailRules: FormRule[] = [
  { type: 'email', message: 'Email không đúng định dạng.' },
  { max: 100, message: 'Email tối đa 100 ký tự.' },
];

export const phoneRules: FormRule[] = [{ pattern: /^\+?\d{8,14}$/, message: 'Số điện thoại không hợp lệ.' }];

/** Ô "Nhập lại mật khẩu": phải khớp với trường mật khẩu tên `field`. */
export function confirmPasswordRules(field: string): FormRule[] {
  return [
    { required: true, message: 'Vui lòng nhập lại mật khẩu.' },
    ({ getFieldValue }) => ({
      validator: (_, value) =>
        !value || getFieldValue(field) === value
          ? Promise.resolve()
          : Promise.reject(new Error('Mật khẩu nhập lại không khớp.')),
    }),
  ];
}
