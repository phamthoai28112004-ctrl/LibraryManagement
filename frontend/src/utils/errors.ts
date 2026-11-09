import type { FormInstance } from 'antd';
import { ApiError } from '../api/http';

export interface ErrorDescription {
  message: string;
  reasons: string[];
}

export function describeError(error: unknown): ErrorDescription {
  if (error instanceof ApiError) return { message: error.message, reasons: error.reasons };
  return { message: 'Đã xảy ra lỗi không mong muốn. Vui lòng thử lại.', reasons: [] };
}

/** Gộp thông báo chính và các lý do thành một chuỗi cho message.error. */
export function errorText(error: unknown): string {
  const { message, reasons } = describeError(error);
  return reasons.length > 0 ? `${message} ${reasons.join(' ')}` : message;
}

/**
 * Gán lỗi theo trường từ backend vào form. Trả về mô tả lỗi còn lại (không thuộc trường nào)
 * để hiển thị chung, hoặc null nếu mọi lỗi đã nằm trên trường.
 */
export function applyFormErrors(form: FormInstance, error: unknown): ErrorDescription | null {
  if (!(error instanceof ApiError)) return describeError(error);

  const known = new Set(form.getFieldsError().map((f) => f.name.join('.')));
  const byField = new Map<string, string[]>();
  for (const item of error.errors) {
    const field = item.field?.replace(/\[\d+\]/g, '');
    if (!field || !known.has(field)) continue;
    byField.set(field, [...(byField.get(field) ?? []), item.message]);
  }

  if (byField.size > 0) {
    form.setFields([...byField].map(([field, errors]) => ({ name: field.split('.'), errors })));
    const remaining = error.errors.filter((e) => !e.field || !known.has(e.field.replace(/\[\d+\]/g, '')));
    return remaining.length > 0 ? { message: error.message, reasons: remaining.map((e) => e.message) } : null;
  }

  return { message: error.message, reasons: error.reasons };
}
